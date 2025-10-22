using System;
using System.Collections.Generic;
using System.Configuration;
using System.Linq;
using System.Net;
using System.Net.Mail;
using System.Web;
using System.Web.Helpers;
using System.Web.Mvc;
using WebsiteBanHang.Models;

namespace WebsiteBanHang.Controllers
{
    public class GioHangController : Controller
    {
        QuanLyBanHangEntities db = new QuanLyBanHangEntities();

        //Hiển thị icon giỏ hàng lên phần header
        public ActionResult GioHangPartial()
        {
            if (TinhTongSoLuong() == 0) //ktra soluong giỏ hàng
            {
                ViewBag.TongSoLuong = 0;
                ViewBag.TongTien = 0;
                return PartialView();
            }
            //Hiển thị tổng tiền và sl sp lên trên icon giỏ hàng
            ViewBag.TongSoLuong = TinhTongSoLuong();
            ViewBag.TongTien = TinhTongTien();

            return PartialView();
        }

        //Thêm giỏ hàng thông thường ko ajax
        public ActionResult ThemGioHang(int MaSP, string strURL)
        {
            //ktra sp có tồn tại trong csdl ko
            SanPham sp = db.SanPhams.SingleOrDefault(n => n.MaSP == MaSP);  //lấy sp với masp tương ứng
            if (sp == null)  //nếu lấy sai masp
            {
                //Trang đường dẫn ko hợp lệ
                Response.StatusCode = 404;
                return null;
            }

            //Lấy giỏ hàng
            List<ItemGioHang> lstGioHang = LayGioHang();

            //trường hợp nếu 1 sp đã tồn tại trong giỏ hàng
            ItemGioHang spCheck = lstGioHang.SingleOrDefault(n => n.MaSP == MaSP);  //ktra sp có trong lst đã tạo hay ko
            if (spCheck != null)
            {
                //ktra số lg tồn trc khi cho kh mua hàng
                if (sp.SoLuongTon < spCheck.SoLuong)
                    return View("ThongBao");
                //nếu sp đã có trong list thì khi thêm vào giỏ hàng sẽ tăng số lượng lên
                spCheck.SoLuong++;
                //và đơn giá sẽ tăng theo giá sp * sl tương ứng
                spCheck.ThanhTien = spCheck.SoLuong * spCheck.DonGia;
                return Redirect(strURL);
            }

            //nếu chưa tồn tại thì thêm vào list
            ItemGioHang itemGH = new ItemGioHang(MaSP);
            if (sp.SoLuongTon < itemGH.SoLuong) //ktra số lg tồn trc khi cho kh mua hàng
                return View("ThongBao");
            lstGioHang.Add(itemGH);
            return Redirect(strURL);
        }

        // GET: GioHang
        //Trang xem giỏ hàng
        public ActionResult XemGioHang()
        {
            //lấy giỏ hàng đã đc tạo
            List<ItemGioHang> lstGioHang = LayGioHang();
            ViewBag.TongSoLuong = TinhTongSoLuong();
            ViewBag.TongTien = TinhTongTien();

            return View(lstGioHang);    //đưa list vào view
        }

        //chỉnh sửa giỏ hàng
        [HttpGet]
        public ActionResult SuaGioHang(int MaSP)
        {
            //ktra session giỏ hàng có tồn tại ko
            if (Session["GioHang"] == null)
            {
                return RedirectToAction("Index", "Home");   //quay về trang chủ
            }
            //ktra sp có tồn tại trong csdl ko
            SanPham sp = db.SanPhams.SingleOrDefault(n => n.MaSP == MaSP);
            if (sp == null)
            {
                //Trang đường dẫn ko hợp lệ
                Response.StatusCode = 404;
                return null;
            }

            //Lấy list giỏ hàng từ session
            List<ItemGioHang> lstGioHang = LayGioHang();

            //ktra xem sp đó có tồn tại trong giỏ hàng hay ko
            ItemGioHang spCheck = lstGioHang.SingleOrDefault(n => n.MaSP == MaSP);
            if (spCheck == null)
            {
                return RedirectToAction("Index", "Home");
            }

            //Lấy list giỏ hàng tạo giao diện
            ViewBag.GioHang = lstGioHang;

            //nếu tồn tại thì
            return View(spCheck);
        }

        //Cập nhật giỏ hàng
        [HttpPost]
        public ActionResult CapNhatGioHang(ItemGioHang itemGH)
        {
            //ktra số lượng tồn sau khi sửa
            SanPham spCheck = db.SanPhams.Single(n => n.MaSP == itemGH.MaSP);
            if (spCheck.SoLuongTon < itemGH.SoLuong)
            {
                return View("ThongBao");
            }

            //update số lg trong session giỏ hàng
            //bc1: Lấy list giỏ hàng từ sesssion giỏ hàng
            List<ItemGioHang> lstGH = LayGioHang();
            //bc2: lấy sp cần update từ trong list giỏ hàng
            ItemGioHang itemGHUpdate = lstGH.Find(n => n.MaSP == itemGH.MaSP);  //pt find dùng để tìm các trường mong muốn
            //bc3: update lại số lg và thành tiền
            itemGHUpdate.SoLuong = itemGH.SoLuong;
            itemGHUpdate.ThanhTien = itemGHUpdate.SoLuong * itemGHUpdate.DonGia;

            return RedirectToAction("XemGioHang");
        }

        //Xóa giỏ hàng
        public ActionResult XoaGioHang(int MaSP)
        {
            //ktra session giỏ hàng có tồn tại ko
            if (Session["GioHang"] == null)
            {
                return RedirectToAction("Index", "Home");
            }
            //ktra sp có tồn tại trong csdl ko
            SanPham sp = db.SanPhams.SingleOrDefault(n => n.MaSP == MaSP);
            if (sp == null)
            {
                //Trang đường dẫn ko hợp lệ
                Response.StatusCode = 404;
                return null;
            }
            //Lấy list giỏ hàng từ session
            List<ItemGioHang> lstGioHang = LayGioHang();
            //ktra xem sp đó có tồn tại trong giỏ hàng hay ko
            ItemGioHang spCheck = lstGioHang.SingleOrDefault(n => n.MaSP == MaSP);
            if (spCheck == null)
            {
                return RedirectToAction("Index", "Home");
            }
            //Xóa item trong giỏ hàng
            lstGioHang.Remove(spCheck);

            return RedirectToAction("XemGioHang");
        }

        //chức năng đặt hàng
        //public ActionResult DatHang(KhachHang kh)
        //{
        //    //ktra session giỏ hàng có tồn tại ko
        //    if (Session["GioHang"] == null)
        //    {
        //        return RedirectToAction("Index", "Home");
        //    }

        //    //kiểm tra từng loại khách hàng
        //    KhachHang khach = new KhachHang();
        //    if(Session["TaiKhoan"] == null)     //nếu session rỗng thì là khách vãng lai
        //    {
        //        //thêm khách hàng vào bảng khách hàng đối vs khách vãng lai
        //        khach = kh; //biến kh được truyền dữ liệu khi nhập thông tin vào form
        //        db.KhachHangs.Add(khach);   //thêm vào bảng kh
        //        db.SaveChanges();   //lưu vào db và tăng mãkh
        //    }
        //    else
        //    {
        //        //đối vs kh là thành viên
        //        ThanhVien tv = (ThanhVien)Session["TaiKhoan"]; //tạo biến tv lấy dữ liệu tù session
        //        khach.TenKH = tv.HoTen; //  gắn dữ liệu vào biến khách hàng
        //        khach.DiaChi = tv.DiaChi;
        //        khach.Email = tv.Email;
        //        khach.SoDienThoai = tv.SoDienThoai;
        //        db.KhachHangs.Add(khach);   //thêm vào bảng kh
        //        db.SaveChanges();   //lưu vào db và tăng mãkh
        //    }

        //    //thêm đơn hàng
        //    DonDatHang ddh = new DonDatHang();

        //    ddh.MaKH = int.Parse(khach.MaKH.ToString()); //thêm vào makh lấy từ kh
        //    ddh.NgayDat = DateTime.Now; //lấy ngày hiện tại trên hệ thống
        //    ddh.TinhTrangGiaoHang = false;
        //    ddh.DaThanhToan = false;
        //    ddh.UuDai = 0;
        //    ddh.DaHuy = false;
        //    ddh.DaXoa = false;
        //    db.DonDatHangs.Add(ddh);    //thêm vào bảng dondathang giá trị ddh
        //    db.SaveChanges();   //update bảng đơn đặt hàng, và tạo mã ddh dùng cho chitietddh

        //    //thêm chi tiết đơn đặt hàng
        //    List<ItemGioHang> lstGH = LayGioHang(); //lấy list giỏ hàng
        //    foreach(var item in lstGH)  //chạy vòng lập để lấy thông tin của từng sp trong giỏ hàng đưa vào chitietddh
        //    {
        //        ChiTietDonDatHang ctdh = new ChiTietDonDatHang();
        //        ctdh.MaDDH = ddh.MaDDH; // lấy mã tù ddh đã tạo
        //        ctdh.MaSP = item.MaSP;
        //        ctdh.TenSP = item.TenSP;
        //        ctdh.SoLuong = item.SoLuong;
        //        ctdh.Dongia = item.DonGia;
        //        db.ChiTietDonDatHangs.Add(ctdh);
        //    }
        //    db.SaveChanges(); //update vào bảng chi tiết đơn đặt hàng

        //    // Nội dung email
        //    string body = "<h2>Thông tin đơn hàng</h2>";
        //    body += $"<p><b>Khách hàng:</b> {khach.TenKH}</p>";
        //    body += $"<p><b>Địa chỉ:</b> {khach.DiaChi}</p>";
        //    body += $"<p><b>Email:</b> {khach.Email}</p>";
        //    body += $"<p><b>Điện thoại:</b> {khach.SoDienThoai}</p>";
        //    body += "<hr/>";
        //    body += "<table border='1' cellpadding='5' cellspacing='0' style='border-collapse:collapse;'>";
        //    body += "<tr><th>Sản phẩm</th><th>Số lượng</th><th>Đơn giá</th><th>Thành tiền</th></tr>";

        //    decimal tongTien = 0;
        //    foreach (var item in lstGH)
        //    {
        //        decimal thanhTien = item.SoLuong * item.DonGia;
        //        body += $"<tr><td>{item.TenSP}</td><td>{item.SoLuong}</td><td>{item.DonGia.ToString("#,##")} VNĐ</td><td>{thanhTien.ToString("#,##")} VNĐ</td></tr>";
        //        tongTien += thanhTien;
        //    }

        //    body += "</table>";
        //    body += $"<h3>Tổng tiền: {tongTien.ToString("#,##")} VNĐ</h3>";
        //    body += "<p>Cảm ơn bạn đã đặt hàng tại Website!</p>";

        //    try
        //    {
        //        MailMessage mail = new MailMessage();
        //        mail.To.Add(khach.Email); // Gửi tới email khách
        //        mail.Subject = "Thông tin đơn hàng từ Website";
        //        mail.Body = body;
        //        mail.IsBodyHtml = true;

        //        mail.From = new MailAddress(System.Configuration.ConfigurationManager.AppSettings["email"]);

        //        SmtpClient smtp = new SmtpClient(); // sử dụng cấu hình trong web.config
        //        smtp.Send(mail);

        //    }
        //    catch (Exception ex)
        //    {
        //        // Xử lý lỗi gửi email
        //        ViewBag.ThongBao = "Gửi email thất bại: " + ex.Message;
        //    }


        //    Session["GioHang"] = null;  //sau khi thêm vào ddh thì giỏ hàng sẽ trống
        //    //return RedirectToAction("XemGioHang");
        //    // đặt hàng thành công sẽ trả về trang đặt hàng thành công
        //    return RedirectToAction("DatHangThanhCong");
        //}
        [HttpPost]
        public ActionResult DatHang(KhachHang kh, string PhuongThucThanhToan, string DiaChiNhanHang)
        {
            // Kiểm tra session giỏ hàng
            if (Session["GioHang"] == null)
            {
                return RedirectToAction("Index", "Home");
            }

            // Nếu chọn VNPay thì chuyển hướng sang ThanhToanVNPay
            if (PhuongThucThanhToan == "VNPay")
            {
                // Lưu lại thông tin khách hàng vào TempData (tạm thời)
                TempData["KhachHang"] = kh;
                return RedirectToAction("ThanhToanVNPay");
            }

            // Ngược lại: xử lý đơn hàng với phương thức COD (thanh toán khi nhận hàng)
            KhachHang khach = new KhachHang();

            if (Session["TaiKhoan"] == null) // Khách vãng lai
            {
                khach = kh;
                db.KhachHangs.Add(khach);
                db.SaveChanges();
            }
            else // Thành viên
            {
                ThanhVien tv = (ThanhVien)Session["TaiKhoan"];
                khach.TenKH = tv.HoTen;
                khach.DiaChi = tv.DiaChi;
                khach.Email = tv.Email;
                khach.SoDienThoai = tv.SoDienThoai;
                db.KhachHangs.Add(khach);
                db.SaveChanges();
            }

            // Tạo đơn đặt hàng
            DonDatHang ddh = new DonDatHang
            {
                MaKH = khach.MaKH,
                NgayDat = DateTime.Now,
                TinhTrangGiaoHang = false,
                DaThanhToan = false,
                UuDai = 0,
                DaHuy = false,
                DaXoa = false,
                DiaChiNhanHang = DiaChiNhanHang // Gán địa chỉ nhận hàng tại đây
            };
            db.DonDatHangs.Add(ddh);
            db.SaveChanges();

            // Thêm chi tiết đơn hàng
            List<ItemGioHang> lstGH = Session["GioHang"] as List<ItemGioHang>;
            foreach (var item in lstGH)
            {
                ChiTietDonDatHang ctdh = new ChiTietDonDatHang
                {
                    MaDDH = ddh.MaDDH,
                    MaSP = item.MaSP,
                    TenSP = item.TenSP,
                    SoLuong = item.SoLuong,
                    Dongia = item.DonGia
                };
                db.ChiTietDonDatHangs.Add(ctdh);

                // Trừ tồn kho
                var sp = db.SanPhams.SingleOrDefault(x => x.MaSP == item.MaSP);
                if (sp != null)
                {
                    sp.SoLuongTon -= item.SoLuong;
                }
            }
            db.SaveChanges();

            // Gửi email xác nhận đơn hàng
            try
            {
                string emailGui = ConfigurationManager.AppSettings["EmailGui"];
                string emailMatKhau = ConfigurationManager.AppSettings["EmailMatKhau"];

                MailMessage mail = new MailMessage();
                mail.To.Add(khach.Email);
                mail.From = new MailAddress(emailGui, "LAPTOP ONLINE");
                mail.Subject = "Xác nhận đơn hàng - LAPTOP ONLINE";

                string body = "<h2>Thông tin đơn hàng</h2>";
                body += $"<p><b>Khách hàng:</b> {khach.TenKH}</p>";
                body += $"<p><b>Địa chỉ:</b> {khach.DiaChi}</p>";
                body += $"<p><b>Email:</b> {khach.Email}</p>";
                body += $"<p><b>Điện thoại:</b> {khach.SoDienThoai}</p>";
                body += "<hr/>";
                body += "<table border='1' cellpadding='5' cellspacing='0' style='border-collapse:collapse;'>";
                body += "<tr><th>Sản phẩm</th><th>Số lượng</th><th>Đơn giá</th><th>Thành tiền</th></tr>";

                decimal tongTien = 0;
                foreach (var item in lstGH)
                {
                    decimal thanhTien = item.SoLuong * item.DonGia;
                    body += $"<tr><td>{item.TenSP}</td><td>{item.SoLuong}</td><td>{item.DonGia.ToString("#,##")} VNĐ</td><td>{thanhTien.ToString("#,##")} VNĐ</td></tr>";
                    tongTien += thanhTien;
                }

                body += "</table>";
                body += $"<h3>Tổng tiền: {tongTien.ToString("#,##")} VNĐ</h3>";
                body += "<p>Cảm ơn bạn đã đặt hàng tại <strong>LAPTOP ONLINE</strong>.</p>";

                mail.Body = body;
                mail.IsBodyHtml = true;

                SmtpClient smtp = new SmtpClient("smtp.gmail.com", 587)
                {
                    Credentials = new NetworkCredential(emailGui, emailMatKhau),
                    EnableSsl = true
                };
                smtp.Send(mail);
            }
            catch (Exception ex)
            {
                ViewBag.ThongBao = "Gửi email thất bại: " + ex.Message;
            }

            // Xóa giỏ hàng
            Session["GioHang"] = null;

            return RedirectToAction("DatHangThanhCong");
        }
    


        #region Methods
        //Lấy giỏ hàng
        public List<ItemGioHang> LayGioHang()
        {
            //nếu giỏ hàng đã tồn tại
            List<ItemGioHang> lstGioHang = Session["GioHang"] as List<ItemGioHang>; //lưu giỏ hàng vào session giohang để quản lý
            if (lstGioHang == null)
            {
                //Nếu session giỏ hàng ko tồn tại thì khởi tạo giỏ hàng
                lstGioHang = new List<ItemGioHang>();
                Session["GioHang"] = lstGioHang;
            }
            return lstGioHang;
        }

        // tính tổng số lg
        public double TinhTongSoLuong()
        {
            //lấy giỏ hàng
            List<ItemGioHang> lstGioHang = Session["GioHang"] as List<ItemGioHang>;
            if (lstGioHang == null)  //nếu chưa có list giỏ hàng thì trả về gtri = 0
            {
                return 0;
            }
            return lstGioHang.Sum(n => n.SoLuong); //trả về tổng số lượng của list giỏ hàng
        }

        //tính tổng tiền
        public decimal TinhTongTien()
        {
            //lấy giỏ hàng
            List<ItemGioHang> lstGioHang = Session["GioHang"] as List<ItemGioHang>;
            if (lstGioHang == null) //nếu chưa có list giỏ hàng thì trả về gtri = 0
            {
                return 0;
            }
            return lstGioHang.Sum(n => n.ThanhTien);    //trả về tổng tiền của list giỏ hàng
        }
        #endregion

        //Giải phóng dung lượng biến db, để ở cuối controller
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (db != null)
                    db.Dispose();
                db.Dispose();
            }
            base.Dispose(disposing);
        }

        // thông báo đặt hàng thành công
        public ActionResult DatHangThanhCong()
        {
            return View();
        }
        public ActionResult ThanhToanVNPay()
        {
            // Lấy thông tin giỏ hàng
            var cart = Session["GioHang"] as List<ItemGioHang>;
            if (cart == null || cart.Count == 0)
                return RedirectToAction("Index", "Home");

            // Lấy tổng tiền đơn hàng
            decimal tongTien = cart.Sum(x => x.ThanhTien);
            int tongTienVNPay = (int)tongTien * 100; // VNPay yêu cầu đơn vị VNĐ * 100

            string vnp_Returnurl = Url.Action("VnPayReturn", "GioHang", null, Request.Url.Scheme); // URL callback sau thanh toán
            string vnp_Url = "https://sandbox.vnpayment.vn/paymentv2/vpcpay.html";
            string vnp_TmnCode = ConfigurationManager.AppSettings["VNP_TmnCode"];
            string vnp_HashSecret = ConfigurationManager.AppSettings["VNP_HashSecret"];

            VnPayLibrary vnpay = new VnPayLibrary();
            vnpay.AddRequestData("vnp_Version", "2.1.0");
            vnpay.AddRequestData("vnp_Command", "pay");
            vnpay.AddRequestData("vnp_TmnCode", vnp_TmnCode);
            vnpay.AddRequestData("vnp_Amount", tongTienVNPay.ToString());
            vnpay.AddRequestData("vnp_CreateDate", DateTime.Now.ToString("yyyyMMddHHmmss"));
            vnpay.AddRequestData("vnp_CurrCode", "VND");
            vnpay.AddRequestData("vnp_IpAddr", Utils.GetIpAddress());
            vnpay.AddRequestData("vnp_Locale", "vn");
            vnpay.AddRequestData("vnp_OrderInfo", "Thanh toan don hang");
            vnpay.AddRequestData("vnp_OrderType", "other");
            vnpay.AddRequestData("vnp_ReturnUrl", vnp_Returnurl);
            vnpay.AddRequestData("vnp_TxnRef", DateTime.Now.Ticks.ToString());

            string paymentUrl = vnpay.CreateRequestUrl(vnp_Url, vnp_HashSecret);

            return Redirect(paymentUrl);
        }

        public ActionResult VnPayReturn()
        {
            var responseData = Request.QueryString;
            VnPayLibrary vnpay = new VnPayLibrary();

            foreach (string key in responseData.AllKeys)
            {
                if (!string.IsNullOrEmpty(key) && key.StartsWith("vnp_"))
                {
                    vnpay.AddResponseData(key, responseData[key]);
                }
            }

            string vnp_HashSecret = ConfigurationManager.AppSettings["VNP_HashSecret"];
            string vnp_SecureHash = Request.QueryString["vnp_SecureHash"];
            bool isValidSignature = vnpay.ValidateSignature(vnp_SecureHash, vnp_HashSecret);

            if (isValidSignature)
            {
                string responseCode = Request.QueryString["vnp_ResponseCode"];
                if (responseCode == "00")
                {
                    // Thanh toán thành công → tạo đơn hàng
                    KhachHang kh = TempData["KhachHang"] as KhachHang ?? new KhachHang();
                    List<ItemGioHang> lstGH = Session["GioHang"] as List<ItemGioHang>;

                    if (Session["TaiKhoan"] == null)
                    {
                        db.KhachHangs.Add(kh);
                        db.SaveChanges();
                    }
                    else
                    {
                        ThanhVien tv = (ThanhVien)Session["TaiKhoan"];
                        kh.TenKH = tv.HoTen;
                        kh.DiaChi = tv.DiaChi;
                        kh.Email = tv.Email;
                        kh.SoDienThoai = tv.SoDienThoai;
                        db.KhachHangs.Add(kh);
                        db.SaveChanges();
                    }

                    string diaChiNhan = TempData["DiaChiNhanHang"] as string;

                    DonDatHang ddh = new DonDatHang
                    {
                        MaKH = kh.MaKH,
                        NgayDat = DateTime.Now,
                        TinhTrangGiaoHang = false,
                        DaThanhToan = true,
                        UuDai = 0,
                        DaHuy = false,
                        DaXoa = false,
                        DiaChiNhanHang = diaChiNhan // Gán địa chỉ nhận hàng
                    };
                    db.DonDatHangs.Add(ddh);
                    db.SaveChanges();

                    foreach (var item in lstGH)
                    {
                        ChiTietDonDatHang ctdh = new ChiTietDonDatHang
                        {
                            MaDDH = ddh.MaDDH,
                            MaSP = item.MaSP,
                            TenSP = item.TenSP,
                            SoLuong = item.SoLuong,
                            Dongia = item.DonGia
                        };
                        db.ChiTietDonDatHangs.Add(ctdh);

                        var sp = db.SanPhams.SingleOrDefault(x => x.MaSP == item.MaSP);
                        if (sp != null)
                        {
                            sp.SoLuongTon -= item.SoLuong;
                        }
                    }
                    db.SaveChanges();

                    // Gửi email xác nhận đơn hàng như bên trên
                    // (bạn có thể tái sử dụng đoạn gửi email từ action DatHang)

                    // Xóa giỏ hàng
                    Session["GioHang"] = null;

                    return RedirectToAction("DatHangThanhCong");
                }
                else
                {
                    ViewBag.ThongBao = "Giao dịch bị huỷ hoặc thất bại!";
                    return View("ThongBao");
                }
            }
            else
            {
                ViewBag.ThongBao = "Sai chữ ký xác thực từ VNPay!";
                return View("ThongBao");
            }
        }


    }
}