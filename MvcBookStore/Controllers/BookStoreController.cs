using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using MvcBookStore.Models;
using MvcBookStore.Controllers;
//list
using PagedList;
using PagedList.Mvc;
using Sitecore.FakeDb;
namespace MvcBookStore.Controllers
{
    public class BookStoreController : Controller
    {
        //Tao 1 doi tuong chua tona bo CSDL tu dbQLBansach
        dbQLBansachDataContext data = new dbQLBansachDataContext();

        private List<SACH> Laysachmoi(int count)
        {
            //Sap xep giam dan theo Ngaycapnhat , lay gia tri count dong dau
            return data.SACHes.OrderByDescending(a => a.Ngaycapnhat).Take(count).ToList();
        }
        // GET: BookStore
        public ActionResult Index(int ? page)
        {
            //Tao bien quy dinh so san pham tren 1 trang
            int pageSize = 8;
            //Tao bien so trang
            int pageNum = (page ?? 1);
            //Lay nhung quyen sach moi nhat
            var sachmoi = Laysachmoi(16);
            return View(sachmoi.ToPagedList(pageNum,pageSize));
        }
        //Them chu de voi tung muc nav
        public ActionResult Loai()
        {
            var loai = from cd in data.Loais select cd;
            return PartialView(loai);
        }
        //Them nha xuat ban voi tung muc nav
        public ActionResult Nhaxuatban()
        {
            var nhaxuatban = from nxb in data.NHAXUATBANs select nxb;
            return PartialView(nhaxuatban);
        }
        //Chia san pham theo chu de
        public ActionResult SPTheoloai(int id,int ? page)
        {
            //Tao bien quy dinh so san pham tren 1 trang
            int pageSize = 8;
            //Tao bien so trang
            int pageNum = (page ?? 1);
            var sach = from s in data.SACHes where s.MaLoai == id select s;
            return View(sach.ToPagedList(pageNum, pageSize));
        }
        //Chia san pham theo Nha Xuat Ban
        public ActionResult SPTheoNXB(int id, int? page)
        {
            //Tao bien quy dinh so san pham tren 1 trang
            int pageSize = 8;
            //Tao bien so trang
            int pageNum = (page ?? 1);
            var sach = from s in data.SACHes where s.MaNXB == id select s;
            return View(sach.ToPagedList(pageNum, pageSize));
        }

        public ActionResult TopBanChay(int? page)
        {
            int pageSize = 12; // Hiển thị 12 sách mỗi trang
            int pageNumber = (page ?? 1);

            // Lấy danh sách sách bán chạy dựa trên số lượng trong CHITIETDONTHANG
            var topSach = from s in data.SACHes
                          join ct in data.CHITIETDONTHANGs on s.Masach equals ct.Masach into sachGroup
                          select new
                          {
                              Sach = s,
                              TongSoLuong = sachGroup.Sum(ct => ct.Soluong ?? 0)
                          };

            // Sắp xếp theo số lượng bán được từ cao đến thấp
            var result = topSach.OrderByDescending(x => x.TongSoLuong)
                                .Select(x => x.Sach)
                                .ToPagedList(pageNumber, pageSize);

            return View(result);
        }

        public ActionResult SapXepSach(int? page, string sortOrder)
        {
            int pageSize = 12; // Hiển thị 12 sách mỗi trang
            int pageNumber = (page ?? 1);

            ViewBag.CurrentSort = sortOrder;

            // Lưu tham số sắp xếp vào ViewBag để duy trì trong quá trình phân trang
            ViewBag.PriceSortParm = String.IsNullOrEmpty(sortOrder) ? "price_asc" : "";
            ViewBag.PriceDescSortParm = sortOrder == "price_desc" ? "" : "price_desc";
            ViewBag.NameSortParm = sortOrder == "name_asc" ? "" : "name_asc";
            ViewBag.NameDescSortParm = sortOrder == "name_desc" ? "" : "name_desc";

            var sach = from s in data.SACHes select s;

            // Sắp xếp theo các tiêu chí
            switch (sortOrder)
            {
                case "price_asc":
                    sach = sach.OrderBy(s => s.Giaban);
                    ViewBag.SortTitle = "Giá tăng dần";
                    break;
                case "price_desc":
                    sach = sach.OrderByDescending(s => s.Giaban);
                    ViewBag.SortTitle = "Giá giảm dần";
                    break;
                case "name_asc":
                    sach = sach.OrderBy(s => s.Tensach);
                    ViewBag.SortTitle = "Tên A - Z";
                    break;
                case "name_desc":
                    sach = sach.OrderByDescending(s => s.Tensach);
                    ViewBag.SortTitle = "Tên Z - A";
                    break;
                default:
                    sach = sach.OrderBy(s => s.Masach);
                    ViewBag.SortTitle = "Danh sách sách";
                    break;
            }

            return View(sach.ToPagedList(pageNumber, pageSize));
        }

        //Lay thong tin chi tiet sach
        public ActionResult Details(int id)
        {
            var sach = from s in data.SACHes
                       where s.Masach == id
                       select s;
            return View(sach.Single());
        }

        public ActionResult Search(string searchString, string searchType, int? page)
        {
            var books = data.SACHes.AsQueryable();

            if (!string.IsNullOrEmpty(searchString))
            {
                switch (searchType)
                {
                    case "DanhMuc":
                        // Tìm theo danh mục (Loai)
                        books = books.Where(s => s.Loai.TenLoai.Contains(searchString));
                        break;
                    case "TacGia":
                        // Tìm theo tác giả
                        var authorIds = data.VIETSACHes
                            .Where(vs => data.TACGIAs.Any(tg => tg.MaTG == vs.MaTG && tg.TenTG.Contains(searchString)))
                            .Select(vs => vs.Masach);
                        books = books.Where(s => authorIds.Contains(s.Masach));
                        break;
                    case "TenSach":
                        // Tìm theo tên sách
                        books = books.Where(s => s.Tensach.Contains(searchString));
                        break;
                    case "TheLoai":
                        // Tìm theo thể loại (tương tự Danh Mục trong trường hợp này)
                        books = books.Where(s => s.Loai.TenLoai.Contains(searchString));
                        break;
                    default:
                        // Mặc định tìm theo tên sách
                        books = books.Where(s => s.Tensach.Contains(searchString));
                        break;
                }
            }

            int pageSize = 8; // Số sách trên mỗi trang
            int pageNumber = (page ?? 1);

            ViewBag.CurrentFilter = searchString;
            ViewBag.SearchType = searchType;
            return View("Index", books.OrderBy(s => s.Masach).ToPagedList(pageNumber, pageSize));
        }

        public ActionResult Thoat()
        {
            Session["Taikhoan"] = null;
            return View();
        }
    }
}