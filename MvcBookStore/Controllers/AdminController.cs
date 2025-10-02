using MvcBookStore.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using PagedList;
using PagedList.Mvc;
using System.IO;

namespace MvcBookStore.Controllers
{
    public class AdminController : Controller
    {
        dbQLBansachDataContext db = new dbQLBansachDataContext();
        // GET: Admin
        public ActionResult Index(DateTime? startDate = null, DateTime? endDate = null,
                                DateTime? productStartDate = null, DateTime? productEndDate = null)
        {
            if (Session["Taikhoanadmin"] == null)
            {
                return RedirectToAction("Login", "Admin");
            }

            // Set default date ranges if not provided
            if (!startDate.HasValue)
                startDate = DateTime.Now.AddDays(-7);

            if (!endDate.HasValue)
                endDate = DateTime.Now;

            if (!productStartDate.HasValue)
                productStartDate = DateTime.Now.AddDays(-30);

            if (!productEndDate.HasValue)
                productEndDate = DateTime.Now;

            // Ensure end date includes the entire day
            endDate = endDate.Value.Date.AddHours(23).AddMinutes(59).AddSeconds(59);
            productEndDate = productEndDate.Value.Date.AddHours(23).AddMinutes(59).AddSeconds(59);

            try
            {
                // Get orders in specified date range
                var revenueOrders = db.DONDATHANGs
                    .Where(d => d.Ngaydat.HasValue && d.Ngaydat >= startDate && d.Ngaydat <= endDate)
                    .ToList();

                var revenueOrderIds = revenueOrders.Select(o => o.MaDonHang).ToList();

                // Calculate total revenue
                decimal totalRevenue = 0;
                if (revenueOrderIds.Any())
                {
                    var revenueDetails = db.CHITIETDONTHANGs
                        .Where(ct => revenueOrderIds.Contains(ct.MaDonHang))
                        .ToList();

                    totalRevenue = revenueDetails.Sum(ct => (decimal)(ct.Soluong ?? 0) * (ct.Dongia ?? 0));
                }

                ViewBag.TongDoanhThu = totalRevenue;
                ViewBag.TongDonHang = db.DONDATHANGs.Count();
                ViewBag.TongKhachHang = db.KHACHHANGs.Count();
                ViewBag.TongSach = db.SACHes.Count();

                // Get product orders in specified date range
                var productOrders = db.DONDATHANGs
                    .Where(d => d.Ngaydat.HasValue && d.Ngaydat >= productStartDate && d.Ngaydat <= productEndDate)
                    .ToList();

                var productOrderIds = productOrders.Select(o => o.MaDonHang).ToList();

                // Get top selling products
                var result = new List<dynamic>();

                if (productOrderIds.Any())
                {
                    var productDetails = db.CHITIETDONTHANGs
                        .Where(ct => productOrderIds.Contains(ct.MaDonHang))
                        .ToList();

                    var topProducts = productDetails
                        .GroupBy(ct => ct.Masach)
                        .Select(g => new {
                            Masach = g.Key,
                            SoLuongDaBan = g.Sum(ct => ct.Soluong ?? 0),
                            DoanhThu = g.Sum(ct => (ct.Soluong ?? 0) * (ct.Dongia ?? 0))
                        })
                        .OrderByDescending(x => x.SoLuongDaBan)
                        .Take(5)
                        .ToList();

                    int index = 1;
                    foreach (var item in topProducts)
                    {
                        var sach = db.SACHes.SingleOrDefault(s => s.Masach == item.Masach);
                        if (sach != null)
                        {
                            dynamic product = new System.Dynamic.ExpandoObject();
                            product.Index = index++;
                            product.Masach = sach.Masach;
                            product.Tensach = sach.Tensach;
                            product.Anhbia = sach.Anhbia ?? "default-book.jpg";
                            product.SoLuongDaBan = item.SoLuongDaBan;
                            product.DoanhThu = item.DoanhThu;
                            result.Add(product);
                        }
                    }
                }

                ViewBag.TopProducts = result;

                // Calculate daily revenue
                var revenueData = new List<dynamic>();

                if (revenueOrders.Any())
                {
                    var revenueDetails = db.CHITIETDONTHANGs
                        .Where(ct => revenueOrderIds.Contains(ct.MaDonHang))
                        .ToList();

                    var dailyRevenue = revenueOrders
                        .GroupBy(o => o.Ngaydat.Value.Date)
                        .Select(g => new {
                            Ngay = g.Key,
                            OrderIds = g.Select(o => o.MaDonHang).ToList()
                        })
                        .OrderBy(x => x.Ngay)
                        .ToList();

                    int index = 1;
                    foreach (var day in dailyRevenue)
                    {
                        var dayDetails = revenueDetails.Where(d => day.OrderIds.Contains(d.MaDonHang)).ToList();
                        decimal dayRevenue = dayDetails.Sum(d => (decimal)(d.Soluong ?? 0) * (d.Dongia ?? 0));

                        dynamic dayData = new System.Dynamic.ExpandoObject();
                        dayData.Index = index++;
                        dayData.Ngay = day.Ngay.ToString("dd/MM/yyyy");
                        dayData.DoanhThu = dayRevenue;
                        dayData.LoiNhuan = dayRevenue * 0.3m; // 30% profit margin
                        revenueData.Add(dayData);
                    }
                }

                ViewBag.RevenueData = revenueData;

                // Handle case when no data is found
                if (revenueData.Count == 0)
                {
                    ViewBag.NoDataMessage = "Không có dữ liệu trong khoảng thời gian đã chọn";
                }
            }
            catch (Exception ex)
            {
                // Log the exception
                ViewBag.ErrorMessage = "Đã xảy ra lỗi khi tải dữ liệu: " + ex.Message;
            }

            return View();
        }
        public ActionResult Sach(int ?page)
        {
            if (Session["Taikhoanadmin"] == null)
            {
                return RedirectToAction("Login", "Admin");
            }
            int pageNumber = (page ?? 1);
            int pageSize = 10;
            //return View(db.SACHes.ToList());
            return View(db.SACHes.ToList().OrderBy(n => n.Masach).ToPagedList(pageNumber, pageSize));
        }
        [HttpGet]
        public ActionResult Login()
        {
            return View();
        }
        [HttpPost]
        public ActionResult Login(FormCollection collection)
        {
            //Gan cac gia tri nguoi dung nhap lieu cac bien
            var tendn = collection["username"];
            var matkhau = collection["password"];
            if(String.IsNullOrEmpty(tendn))
            {
                ViewData["Loi1"] = "Phải nhập tên đăng nhập!";
            }
            else if(String.IsNullOrEmpty(matkhau))
            {
                ViewData["Loi2"] = "Phải nhập mật khẩu!";
            }
            else
            {
                //Gan gia tri cho doi tuong duoc tao moi
                Admin ad = db.Admins.SingleOrDefault(n => n.UserAdmin == tendn && n.PassAdmin == matkhau);
                if (ad != null)
                {
                    Session["Ten"] = ad.Hoten;
                    Session["Taikhoanadmin"] = ad;
                    return RedirectToAction("Index", "Admin");
                }
                else
                    ViewBag.Thongbao = "Tên đăng nhập hoặc mật khẩu không đúng!";
            }
            return View();
        }
        [HttpGet]
        public ActionResult ThemmoiSach()
        {
            if (Session["Taikhoanadmin"] == null)
            {
                return RedirectToAction("Login", "Admin");
            }
            //Dua du lieu vao dropdownList
            //Lay ds tu table LOAI, sap xep theo ten loai, cho lay gia tri Ma Loai, hien thi Tenloai
            ViewBag.MaLoai = new SelectList(db.Loais.ToList().OrderBy(n => n.TenLoai), "MaLoai", "TenLoai");
            ViewBag.MaNXB = new SelectList(db.NHAXUATBANs.ToList().OrderBy(n => n.TenNXB), "MaNXB", "TenNXB");
            return View();
        }
        [HttpPost]
        [ValidateInput(false)]
        public ActionResult ThemmoiSach(SACH sach, HttpPostedFileBase fileupload)
        {
            if (Session["Taikhoanadmin"] == null)
            {
                return RedirectToAction("Login", "Admin");
            }
            //Dua du lieu vao dropdownload
            ViewBag.MaLoai = new SelectList(db.Loais.ToList().OrderBy(n => n.TenLoai), "MaLoai", "TenLoai");
            ViewBag.MaNXB = new SelectList(db.NHAXUATBANs.ToList().OrderBy(n => n.TenNXB), "MaNXB", "TenNXB");
            //Kiem tra duong dan file
            if(fileupload==null)
            {
                ViewBag.Thongbao = "Vui lòng chọn ảnh nền!";
                return View();
            }
            //Them vao CSDL
            else
            {
                if (ModelState.IsValid)
                {
                    //Luu ten file, luu y bo sung thu vien
                    var fileName = Path.GetFileName(fileupload.FileName);
                    //Luu duong dan cua file
                    var path = Path.Combine(Server.MapPath("~/images/anhsp/"), fileName);
                    //Kiem tra anh da ton tai hay chua
                    if (System.IO.File.Exists(path))
                    {
                        ViewBag.Thongbao = "Hình ảnh đã tồn tại tên tương tự! Vui lòng đặt tên khác!";
                    }
                    else
                    {
                        //Luu hinh anh vao duong dan
                        fileupload.SaveAs(path);
                    }
                    sach.Anhbia = fileName;
                    //Luu vao CSDL
                    db.SACHes.InsertOnSubmit(sach);
                    db.SubmitChanges();
                }
            }
            return View();
        }
        public ActionResult Chitietsach(int id)
        {
            //Lay doi tuong sach theo ma
            SACH sach = db.SACHes.SingleOrDefault(n => n.Masach == id);
            ViewBag.Masach = sach.Masach;
            if(sach==null)
            {
                Response.StatusCode = 404;
                return null;
            }
            return View(sach);
        }
        public ActionResult Xoasach(int id)
        {
            //Lay ra doi tuong sach can xoa theo ma
            SACH sach = db.SACHes.SingleOrDefault(n => n.Masach == id);
            ViewBag.Masach = sach.Masach;
            if(sach==null)
            {
                Response.StatusCode = 404;
                return null;
            }
            return View(sach);
        }
        [HttpPost,ActionName("Xoasach")]
        public ActionResult Xacnhanxoa(int id)
        {
            //Lay ra doi tuong sach can xoa theo ma
            SACH sach = db.SACHes.SingleOrDefault(n => n.Masach == id);
            ViewBag.Masach = sach.Masach;
            if (sach == null)
            {
                Response.StatusCode = 404;
                return null;
            }
            db.SACHes.DeleteOnSubmit(sach);
            db.SubmitChanges();
            return RedirectToAction("Sach");
        }
        //Sua san pham
        [HttpGet]
        public ActionResult Suasach(int id)
        {
            //Lay ra doi tuong sach can xoa theo ma
            SACH sach = db.SACHes.SingleOrDefault(n => n.Masach == id);
            if (sach == null)
            {
                Response.StatusCode = 404;
                return null;
            }
            //Lay ds tu table LOAI, sap xep theo ten loai, cho lay gia tri Ma Loai, hien thi Tenloai
            ViewBag.MaLoai = new SelectList(db.Loais.ToList().OrderBy(n => n.TenLoai), "MaLoai", "TenLoai");
            ViewBag.MaNXB = new SelectList(db.NHAXUATBANs.ToList().OrderBy(n => n.TenNXB), "MaNXB", "TenNXB");
            return View(sach);
        }
        [HttpPost]
        [ValidateInput(false)]
        public ActionResult Suasach(SACH sach, HttpPostedFileBase fileupload)
        {
            if (Session["Taikhoanadmin"] == null)
            {
                return RedirectToAction("Login", "Admin");
            }
            //Dua du lieu vao dropdownload
            ViewBag.MaLoai = new SelectList(db.Loais.ToList().OrderBy(n => n.TenLoai), "MaLoai", "TenLoai");
            ViewBag.MaNXB = new SelectList(db.NHAXUATBANs.ToList().OrderBy(n => n.TenNXB), "MaNXB", "TenNXB");
            //Kiem tra duong dan file
            if (fileupload == null)
            {
                ViewBag.Thongbao = "Vui lòng chọn ảnh nền!";
                return View();
            }
            //Them vao CSDL
            else
            {
                if (ModelState.IsValid)
                {
                    //Luu ten file, luu y bo sung thu vien
                    var fileName = Path.GetFileName(fileupload.FileName);
                    //Luu duong dan cua file
                    var path = Path.Combine(Server.MapPath("~/images/anhsp/"), fileName);
                    //Kiem tra anh da ton tai hay chua
                    if (System.IO.File.Exists(path))
                    {
                        ViewBag.Thongbao = "Hình ảnh đã tồn tại tên tương tự! Vui lòng đặt tên khác!";
                    }
                    else
                    {
                        //Luu hinh anh vao duong dan
                        fileupload.SaveAs(path);
                    }
                    sach.Anhbia = fileName;
                    //Luu vao CSDL
                    UpdateModel(sach);
                    db.SubmitChanges();
                }
            }
            return RedirectToAction("Sach");
        }

        public ActionResult DonHang(int? page)
        {
            if (Session["Taikhoanadmin"] == null)
            {
                return RedirectToAction("Login", "Admin");
            }
            int pageNumber = (page ?? 1);
            int pageSize = 10;
            return View(db.DONDATHANGs.ToList().OrderBy(n => n.MaDonHang).ToPagedList(pageNumber, pageSize));
        }
        //Đơn hàng
        public ActionResult Chitietdonhang(int id)
        {
            //Lay doi tuong sach theo ma
            CHITIETDONTHANG dh = db.CHITIETDONTHANGs.FirstOrDefault(n => n.MaDonHang == id);
            ViewBag.MaDonHang = dh.MaDonHang;
            if (dh == null)
            {
                Response.StatusCode = 404;
                return null;
            }
            return View(dh);
        }
        [HttpGet]
        public ActionResult Suadonhang(int id)
        {
            DONDATHANG dh = db.DONDATHANGs.SingleOrDefault(n => n.MaDonHang == id);
            if (dh == null)
            {
                Response.StatusCode = 404;
                return null;
            }
            return View(dh);
        }

        [HttpPost]
        public ActionResult Suadonhang(DONDATHANG dh)
        {
            if (Session["Taikhoanadmin"] == null)
            {
                return RedirectToAction("Login", "Admin");
            }
            if (ModelState.IsValid)
            {
                DONDATHANG orderUpdate = db.DONDATHANGs.SingleOrDefault(n => n.MaDonHang == dh.MaDonHang);
                if (orderUpdate != null)
                {
                    orderUpdate.Ngaydat = dh.Ngaydat;
                    orderUpdate.Ngaygiao = dh.Ngaygiao;
                    orderUpdate.Tinhtranggiaohang = dh.Tinhtranggiaohang;
                    orderUpdate.Dathanhtoan = dh.Dathanhtoan;
                    db.SubmitChanges();
                }
                return RedirectToAction("DonHang");
            }
            return View(dh);
        }
        //Người dùng
        public ActionResult Chitietnguoidung(int id)
        {
            //Lay doi tuong nguoi dung theo ma
            KHACHHANG nguoidung = db.KHACHHANGs.SingleOrDefault(n => n.MaKH == id);
            ViewBag.MaKH = nguoidung.MaKH;
            if (nguoidung == null)
            {
                Response.StatusCode = 404;
                return null;
            }
            return View(nguoidung);
        }

        //Phân loại sách
        public ActionResult Loai(int? page)
        {
            if (Session["Taikhoanadmin"] == null)
            {
                return RedirectToAction("Login", "Admin");
            }
            int pageNumber = (page ?? 1);
            int pageSize = 10;
            //return View(db.SACHes.ToList());
            return View(db.Loais.ToList().OrderBy(n => n.MaLoai).ToPagedList(pageNumber, pageSize));
        }
        [HttpGet]
        public ActionResult ThemmoiLoai()
        {
            if (Session["Taikhoanadmin"] == null)
            {
                return RedirectToAction("Login", "Admin");
            }
            return View();
        }

        [HttpPost]
        public ActionResult ThemmoiLoai(Loai loai)
        {
            if (Session["Taikhoanadmin"] == null)
            {
                return RedirectToAction("Login", "Admin");
            }
            if (ModelState.IsValid)
            {
                db.Loais.InsertOnSubmit(loai);
                db.SubmitChanges();
                return RedirectToAction("Loai");
            }
            return View(loai);
        }

        [HttpGet]
        public ActionResult SuaLoai(int id)
        {
            Loai loai = db.Loais.SingleOrDefault(n => n.MaLoai == id);
            if (loai == null)
            {
                Response.StatusCode = 404;
                return null;
            }
            return View(loai);
        }

        [HttpPost]
        public ActionResult SuaLoai(Loai loai)
        {
            if (Session["Taikhoanadmin"] == null)
            {
                return RedirectToAction("Login", "Admin");
            }
            if (ModelState.IsValid)
            {
                Loai loaiUpdate = db.Loais.SingleOrDefault(n => n.MaLoai == loai.MaLoai);
                if (loaiUpdate != null)
                {
                    loaiUpdate.TenLoai = loai.TenLoai;
                    db.SubmitChanges();
                }
                return RedirectToAction("Loai");
            }
            return View(loai);
        }

        [HttpGet]
        public ActionResult XoaLoai(int id)
        {
            Loai loai = db.Loais.SingleOrDefault(n => n.MaLoai == id);
            if (loai == null)
            {
                Response.StatusCode = 404;
                return null;
            }
            return View(loai);
        }

        [HttpPost, ActionName("XoaLoai")]
        public ActionResult XacNhanXoaLoai(int id)
        {
            Loai loai = db.Loais.SingleOrDefault(n => n.MaLoai == id);
            if (loai == null)
            {
                Response.StatusCode = 404;
                return null;
            }
            db.Loais.DeleteOnSubmit(loai);
            db.SubmitChanges();
            return RedirectToAction("Loai");
        }


        //Phân loại sách
        public ActionResult NXB(int? page)
        {
            if (Session["Taikhoanadmin"] == null)
            {
                return RedirectToAction("Login", "Admin");
            }
            int pageNumber = (page ?? 1);
            int pageSize = 10;
            //return View(db.SACHes.ToList());
            return View(db.NHAXUATBANs.ToList().OrderBy(n => n.MaNXB).ToPagedList(pageNumber, pageSize));
        }
        // Thêm mới nhà xuất bản
        [HttpGet]
        public ActionResult ThemmoiNXB()
        {
            if (Session["Taikhoanadmin"] == null)
            {
                return RedirectToAction("Login", "Admin");
            }
            return View();
        }

        [HttpPost]
        public ActionResult ThemmoiNXB(NHAXUATBAN nxb)
        {
            if (Session["Taikhoanadmin"] == null)
            {
                return RedirectToAction("Login", "Admin");
            }
            if (ModelState.IsValid)
            {
                db.NHAXUATBANs.InsertOnSubmit(nxb);
                db.SubmitChanges();
                return RedirectToAction("NXB");
            }
            return View(nxb);
        }

        // Sửa nhà xuất bản
        [HttpGet]
        public ActionResult SuaNXB(int id)
        {
            NHAXUATBAN nxb = db.NHAXUATBANs.SingleOrDefault(n => n.MaNXB == id);
            if (nxb == null)
            {
                Response.StatusCode = 404;
                return null;
            }
            return View(nxb);
        }

        [HttpPost]
        public ActionResult SuaNXB(NHAXUATBAN nxb)
        {
            if (Session["Taikhoanadmin"] == null)
            {
                return RedirectToAction("Login", "Admin");
            }
            if (ModelState.IsValid)
            {
                NHAXUATBAN nxbUpdate = db.NHAXUATBANs.SingleOrDefault(n => n.MaNXB == nxb.MaNXB);
                if (nxbUpdate != null)
                {
                    nxbUpdate.TenNXB = nxb.TenNXB;
                    nxbUpdate.Diachi = nxb.Diachi;
                    nxbUpdate.DienThoai = nxb.DienThoai;
                    db.SubmitChanges();
                }
                return RedirectToAction("NXB");
            }
            return View(nxb);
        }

        // Xóa nhà xuất bản
        [HttpGet]
        public ActionResult XoaNXB(int id)
        {
            NHAXUATBAN nxb = db.NHAXUATBANs.SingleOrDefault(n => n.MaNXB == id);
            if (nxb == null)
            {
                Response.StatusCode = 404;
                return null;
            }
            return View(nxb);
        }

        [HttpPost, ActionName("XoaNXB")]
        public ActionResult XacNhanXoaNXB(int id)
        {
            NHAXUATBAN nxb = db.NHAXUATBANs.SingleOrDefault(n => n.MaNXB == id);
            if (nxb == null)
            {
                Response.StatusCode = 404;
                return null;
            }
            db.NHAXUATBANs.DeleteOnSubmit(nxb);
            db.SubmitChanges();
            return RedirectToAction("NXB");
        }

        // GET: Admin/Logout 
        public ActionResult Logout()
        {
            return View();
        }

        [HttpPost]
        [ActionName("Logout")]
        public ActionResult LogoutConfirmed()
        {
            Session["Taikhoanadmin"] = null;
            Session["Ten"] = null;
            return RedirectToAction("Login", "Admin");
        }
    }
}