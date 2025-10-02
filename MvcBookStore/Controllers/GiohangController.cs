using MvcBookStore.Models;
using MvcBookStore.Others;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace MvcBookStore.Controllers
{
    public class GiohangController : Controller
    {
        // Create data object containing data from dbBansach model
        dbQLBansachDataContext data = new dbQLBansachDataContext();

        // Get shopping cart
        public List<Giohang> Laygiohang()
        {
            List<Giohang> lstGiohang = Session["Giohang"] as List<Giohang>;
            if (lstGiohang == null)
            {
                // If cart doesn't exist, initialize lstGiohang
                lstGiohang = new List<Giohang>();
                Session["Giohang"] = lstGiohang;
            }
            return lstGiohang;
        }

        // Add to cart
        public ActionResult ThemGiohang(int iMasach, string strURL)
        {
            // Get cart session
            List<Giohang> lstGiohang = Laygiohang();
            // Check if book exists in Session["Giohang"]
            Giohang sanpham = lstGiohang.Find(n => n.iMasach == iMasach);
            if (sanpham == null)
            {
                sanpham = new Giohang(iMasach);
                lstGiohang.Add(sanpham);
                return Redirect(strURL);
            }
            else
            {
                sanpham.iSoluong++;
                return Redirect(strURL);
            }
        }

        // Total quantity
        private int TongSoLuong()
        {
            int iTongSoLuong = 0;
            List<Giohang> lstGiohang = Session["GioHang"] as List<Giohang>;
            if (lstGiohang != null)
            {
                iTongSoLuong = lstGiohang.Sum(n => n.iSoluong);
            }
            return iTongSoLuong;
        }

        // Total price
        private double TongTien()
        {
            double iTongTien = 0;
            List<Giohang> lstGiohang = Session["GioHang"] as List<Giohang>;
            if (lstGiohang != null)
            {
                iTongTien = lstGiohang.Sum(n => n.dThanhtien);
            }
            return iTongTien;
        }

        // Build shopping cart page
        public ActionResult GioHang()
        {
            List<Giohang> lstGiohang = Laygiohang();
            if (lstGiohang.Count == 0)
            {
                return RedirectToAction("Index", "BookStore");
            }
            ViewBag.Tongsoluong = TongSoLuong();
            ViewBag.Tongtien = TongTien();
            return View(lstGiohang);
        }

        // Remove from cart
        public ActionResult XoaGiohang(int iMaSP)
        {
            // Get cart from Session
            List<Giohang> lstGiohang = Laygiohang();
            // Check if product exists in Session["Giohang"]
            Giohang sanpham = lstGiohang.SingleOrDefault(n => n.iMasach == iMaSP);
            // If product exists, allow modification of quantity
            if (sanpham != null)
            {
                lstGiohang.RemoveAll(n => n.iMasach == iMaSP);
                return RedirectToAction("GioHang");
            }
            if (lstGiohang.Count == 0)
            {
                return RedirectToAction("Index", "BookStore");
            }
            return RedirectToAction("GioHang");
        }

        // Update cart
        public ActionResult CapnhatGiohang(int iMaSP, FormCollection f)
        {
            // Get cart from Session
            List<Giohang> lstGiohang = Laygiohang();
            // Check if book exists in Session["Giohang"]
            Giohang sanpham = lstGiohang.SingleOrDefault(n => n.iMasach == iMaSP);
            // If exists, allow quantity change
            if (sanpham != null)
            {
                sanpham.iSoluong = int.Parse(f["txtSoluong"].ToString());
            }
            return RedirectToAction("GioHang");
        }

        // Clear all cart
        public ActionResult XoaTatcaGiohang()
        {
            // Get cart from Session
            List<Giohang> lstGiohang = Laygiohang();
            lstGiohang.Clear();
            return RedirectToAction("Index", "BookStore");
        }

        // Show DatHang view to update order information
        [HttpGet]
        public ActionResult DatHang()
        {
            // Check if logged in
            if (Session["Taikhoan"] == null || Session["Taikhoan"].ToString() == "")
            {
                return RedirectToAction("Dangnhap", "Nguoidung");
            }
            if (Session["Giohang"] == null)
            {
                return RedirectToAction("Index", "BookStore");
            }
            // Get cart from Session
            List<Giohang> lstGiohang = Laygiohang();
            ViewBag.Tongsoluong = TongSoLuong();
            ViewBag.Tongtien = TongTien();
            return View(lstGiohang);
        }

        [HttpPost]
        public ActionResult DatHang(FormCollection collection)
        {
            // Add Order
            DONDATHANG ddh = new DONDATHANG();
            KHACHHANG kh = (KHACHHANG)Session["Taikhoan"];
            List<Giohang> gh = Laygiohang();
            ddh.MaKH = kh.MaKH;
            ddh.Ngaydat = DateTime.Now;
            ddh.Ngaygiao = DateTime.Now.AddDays(7); // Default to 7 days delivery
            ddh.Tinhtranggiaohang = false;
            ddh.Dathanhtoan = false;
            data.DONDATHANGs.InsertOnSubmit(ddh);
            data.SubmitChanges();

            // Add order details
            foreach (var item in gh)
            {
                CHITIETDONTHANG ctdh = new CHITIETDONTHANG();
                ctdh.MaDonHang = ddh.MaDonHang;
                ctdh.Masach = item.iMasach;
                ctdh.Soluong = item.iSoluong;
                ctdh.Dongia = (decimal)item.dDonggia;
                data.CHITIETDONTHANGs.InsertOnSubmit(ctdh);
            }
            data.SubmitChanges();
            Session["Giohang"] = null;
            return RedirectToAction("Xacnhandonhang", "Giohang");
        }

        public ActionResult Xacnhandonhang()
        {
            return View();
        }

        //---------------------------------------------------------Lịch Sử Đơn Hàng--------------------------------------------//
        public ActionResult LichSuDonHang()
        {
            // Check if user is logged in
            if (Session["Taikhoan"] == null || Session["Taikhoan"].ToString() == "")
            {
                return RedirectToAction("Dangnhap", "Nguoidung");
            }

            try
            {
                // Get current customer
                KHACHHANG kh = (KHACHHANG)Session["Taikhoan"];

                // Get all orders for this customer
                var donhang = from dh in data.DONDATHANGs
                              where dh.MaKH == kh.MaKH
                              orderby dh.Ngaydat descending
                              select dh;

                return View(donhang.ToList());
            }
            catch (Exception ex)
            {
                // Log the error (you could add proper logging here)
                ViewBag.Error = "Có lỗi xảy ra: " + ex.Message;
                return View(new List<DONDATHANG>());
            }
        }

        public ActionResult ChiTietDonHang(int id)
        {
            // Check if user is logged in
            if (Session["Taikhoan"] == null || Session["Taikhoan"].ToString() == "")
            {
                return RedirectToAction("Dangnhap", "Nguoidung");
            }

            try
            {
                // Get current customer
                KHACHHANG kh = (KHACHHANG)Session["Taikhoan"];

                // Get the order
                var donhang = data.DONDATHANGs.SingleOrDefault(dh => dh.MaDonHang == id && dh.MaKH == kh.MaKH);

                if (donhang == null)
                {
                    // Order not found or doesn't belong to this customer
                    TempData["Message"] = "Không tìm thấy đơn hàng hoặc bạn không có quyền xem đơn hàng này.";
                    return RedirectToAction("LichSuDonHang");
                }

                // Get order details
                var chitiet = from ct in data.CHITIETDONTHANGs
                              where ct.MaDonHang == id
                              select ct;

                // Pre-fetch all book information to avoid LINQ queries in the view
                var sachIds = chitiet.Select(c => c.Masach).ToList();
                var sachList = data.SACHes.Where(s => sachIds.Contains(s.Masach)).ToList();

                // Create a dictionary of book info to pass to the view
                var sachInfo = sachList.ToDictionary(s => s.Masach);

                ViewBag.SachInfo = sachInfo;
                ViewBag.DonHang = donhang;
                return View(chitiet.ToList());
            }
            catch (Exception ex)
            {
                // Log the error
                TempData["Error"] = "Có lỗi xảy ra: " + ex.Message;
                return RedirectToAction("LichSuDonHang");
            }
        }
        // Cập nhật phương thức này trong GiohangController
        public ActionResult HuyDonHang(int id)
        {
            // Kiểm tra đăng nhập
            if (Session["Taikhoan"] == null || Session["Taikhoan"].ToString() == "")
            {
                return RedirectToAction("Dangnhap", "Nguoidung");
            }

            try
            {
                // Lấy thông tin khách hàng hiện tại
                KHACHHANG kh = (KHACHHANG)Session["Taikhoan"];

                // Lấy đơn hàng cần hủy
                var donhang = data.DONDATHANGs.SingleOrDefault(dh => dh.MaDonHang == id && dh.MaKH == kh.MaKH);

                if (donhang == null)
                {
                    TempData["Error"] = "Không tìm thấy đơn hàng hoặc bạn không có quyền hủy đơn hàng này.";
                    return RedirectToAction("LichSuDonHang");
                }

                // Kiểm tra nếu đơn hàng đã được giao
                if (donhang.Tinhtranggiaohang == true)
                {
                    TempData["Error"] = "Không thể hủy đơn hàng đã được giao.";
                    return RedirectToAction("LichSuDonHang");
                }

                // Vì không thể thêm cột mới vào database hiện tại, chúng ta sẽ đánh dấu đơn hàng đã hủy
                // bằng cách đặt ngày giao là null và đặt trạng thái thanh toán là null (hoặc false)

                // Ghi chú: Đây là giải pháp tạm thời. Lý tưởng nhất là thêm cột DaHuy vào bảng DONDATHANG

                donhang.Ngaygiao = null;        // Đánh dấu đã hủy
                donhang.Dathanhtoan = false;    // Đảm bảo đơn hàng được đánh dấu là chưa thanh toán
                data.SubmitChanges();

                // Trả lại số lượng sản phẩm vào kho
                var chitietdonhang = data.CHITIETDONTHANGs.Where(ct => ct.MaDonHang == id);
                foreach (var item in chitietdonhang)
                {
                    // Lấy sản phẩm từ kho
                    var sanpham = data.SACHes.SingleOrDefault(s => s.Masach == item.Masach);
                    if (sanpham != null)
                    {
                        // Cộng lại số lượng đã đặt vào số lượng tồn
                        sanpham.Soluongton += item.Soluong ?? 0;
                    }
                }
                data.SubmitChanges();

                TempData["Success"] = "Đơn hàng #" + id + " đã được hủy thành công.";
                return RedirectToAction("LichSuDonHang");
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Có lỗi xảy ra khi hủy đơn hàng: " + ex.Message;
                return RedirectToAction("LichSuDonHang");
            }
        }

        //-----------------------------------------------------Momo--------------------------------------------------------//
        [HttpPost]
        public ActionResult XuLyThanhToan(FormCollection collection)
        {
            string paymentMethod = collection["paymentMethod"];

            if (paymentMethod == "momo")
            {
                return ThanhToanMomo();
            }
            else
            {
                // Thanh toán COD mặc định
                return DatHang(collection);
            }
        }

        public ActionResult ThanhToanMomo()
        {
            // Cấu hình MoMo
            string endpoint = "https://test-payment.momo.vn/gw_payment/transactionProcessor";
            string partnerCode = "MOMO";
            string accessKey = "F8BBA842ECF85";
            string secretKey = "K951B6PE1waDMi640xX08PD3vg6EkVlz";

            // Thông tin đơn hàng
            string orderInfo = "BookStore - Thanh toán đơn hàng sách";
            string amount = TongTien().ToString();
            string orderId = DateTime.Now.Ticks.ToString();
            string requestId = DateTime.Now.Ticks.ToString();

            // URL nhận kết quả từ MoMo
            string returnUrl = Url.Action("KetQuaMomo", "Giohang", null, Request.Url.Scheme);
            string notifyUrl = Url.Action("ThongBaoMomo", "Giohang", null, Request.Url.Scheme);

            string extraData = "";

            // Tạo chuỗi chữ ký
            string rawHash =
                "partnerCode=" + partnerCode +
                "&accessKey=" + accessKey +
                "&requestId=" + requestId +
                "&amount=" + amount +
                "&orderId=" + orderId +
                "&orderInfo=" + orderInfo +
                "&returnUrl=" + returnUrl +
                "&notifyUrl=" + notifyUrl +
                "&extraData=" + extraData;

            MoMoSecurity crypto = new MoMoSecurity();
            string signature = crypto.signSHA256(rawHash, secretKey);

            // Tạo đối tượng JSON để gửi đến MoMo
            JObject message = new JObject
            {
                { "partnerCode", partnerCode },
                { "accessKey", accessKey },
                { "requestId", requestId },
                { "amount", amount },
                { "orderId", orderId },
                { "orderInfo", orderInfo },
                { "returnUrl", returnUrl },
                { "notifyUrl", notifyUrl },
                { "extraData", extraData },
                { "requestType", "captureMoMoWallet" },
                { "signature", signature }
            };

            // Gửi yêu cầu đến MoMo
            string responseFromMomo = PaymentRequest.sendPaymentRequest(endpoint, message.ToString());
            JObject jmessage = JObject.Parse(responseFromMomo);

            // Kiểm tra kết quả và lưu đơn hàng vào CSDL
            if (jmessage.GetValue("errorCode").ToString() == "0")
            {
                // Lưu thông tin đơn hàng vào session để xử lý sau khi thanh toán thành công
                Session["OrderInfo"] = new
                {
                    OrderId = orderId,
                    Amount = amount,
                    PaymentMethod = "MOMO"
                };

                // Chuyển hướng đến trang thanh toán của MoMo
                return Redirect(jmessage.GetValue("payUrl").ToString());
            }
            else
            {
                // Xử lý lỗi
                ViewBag.Error = "Lỗi kết nối đến MoMo: " + jmessage.GetValue("message");
                return View("DatHang", Laygiohang());
            }
        }

        public ActionResult KetQuaMomo()
        {
            // Nhận kết quả từ MoMo
            string errorCode = Request.QueryString["errorCode"];

            if (errorCode == "0")
            {
                // Thanh toán thành công, tạo đơn hàng
                DONDATHANG ddh = new DONDATHANG();
                KHACHHANG kh = (KHACHHANG)Session["Taikhoan"];
                List<Giohang> gh = Laygiohang();

                ddh.MaKH = kh.MaKH;
                ddh.Ngaydat = DateTime.Now;
                ddh.Ngaygiao = DateTime.Now.AddDays(7);
                ddh.Tinhtranggiaohang = false;
                ddh.Dathanhtoan = true; // Đã thanh toán qua MoMo

                data.DONDATHANGs.InsertOnSubmit(ddh);
                data.SubmitChanges();

                // Thêm chi tiết đơn hàng
                foreach (var item in gh)
                {
                    CHITIETDONTHANG ctdh = new CHITIETDONTHANG();
                    ctdh.MaDonHang = ddh.MaDonHang;
                    ctdh.Masach = item.iMasach;
                    ctdh.Soluong = item.iSoluong;
                    ctdh.Dongia = (decimal)item.dDonggia;

                    data.CHITIETDONTHANGs.InsertOnSubmit(ctdh);
                }

                data.SubmitChanges();
                Session["Giohang"] = null;

                ViewBag.Success = "Thanh toán thành công qua MoMo!";
                return View("Xacnhandonhang");
            }
            else
            {
                // Thanh toán thất bại
                List<Giohang> lstGiohang = Laygiohang();

                // Cập nhật ViewBag để tránh lỗi null
                ViewBag.Tongsoluong = TongSoLuong();
                ViewBag.Tongtien = TongTien();

                ViewBag.Error = "Thanh toán MoMo không thành công. Vui lòng thử lại hoặc chọn phương thức thanh toán khác.";

                // Trả về view DatHang với giỏ hàng hiện tại
                return View("DatHang", lstGiohang);
            }
        }

        [HttpPost]
        public ActionResult ThongBaoMomo()
        {
            // Xử lý thông báo từ MoMo (webhook)
            // Trong môi trường thực tế, cần kiểm tra chữ ký và cập nhật trạng thái đơn hàng
            return Json(new { success = true });
        }
    }
}