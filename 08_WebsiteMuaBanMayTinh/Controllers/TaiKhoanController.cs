using _08_WebsiteMuaBanMayTinh.Models;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Data.Entity.Infrastructure;
using System.IO;
using System.Linq;
using System.Net;
using System.Web;
using System.Web.Mvc;

namespace _08_WebsiteMuaBanMayTinh.Controllers
{
    public class TaiKhoanController : Controller
    {
        private QL_BANMTEntities db = new QL_BANMTEntities();

        public ActionResult DangNhap()
        {
            return View();
        }

        public ActionResult DangKy()
        {
            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public ActionResult XuLyDangNhap(DangNhap model)
        {
            if (!ModelState.IsValid)
            {
                return View("DangNhap", model);
            }

            string hashedPassword = MySecurity.HashMD5(model.Password);

            var user = db.TAIKHOANs.FirstOrDefault(
                tk => tk.EMAIL_TK == model.Email && tk.MATKHAU == hashedPassword
            );

            if (user != null)
            {
                Session["UserID"] = user.MATK;
                Session["UserEmail"] = user.EMAIL_TK;

                var listGH_DB = db.GIOHANGs.Where(g => g.MATK == user.MATK).ToList();
                List<ItemGioHang> lstGioHang = new List<ItemGioHang>();

                foreach (var itemDB in listGH_DB)
                {
                    ItemGioHang itemMoi = new ItemGioHang(itemDB.MASP);
                    itemMoi.iSoLuong = (int)itemDB.SOLUONG;
                    lstGioHang.Add(itemMoi);
                }
                Session["GioHang"] = lstGioHang;

                if (user.LOAI_TAIKHOAN == "Admin")
                {
                    Session["AccountType"] = "Admin";
                    return RedirectToAction("TrangAdmin", "Admin");
                }
                else if (user.LOAI_TAIKHOAN == "NhanVien")
                {
                    Session["AccountType"] = "NhanVien";
                    return RedirectToAction("TrangAdmin", "Admin");
                }
                else
                {
                    Session["AccountType"] = "Customer";

                    var customer = db.KHACHHANGs.FirstOrDefault(kh => kh.MAKH == user.MAKH);
                    if (customer != null)
                    {
                        Session["UserName"] = customer.TENKH;
                    }

                    return RedirectToAction("TrangChu", "Home");
                }
            }
            else
            {
                ModelState.AddModelError("", "Đăng nhập thất bại. Kiểm tra lại Email hoặc Mật khẩu.");
                return View("DangNhap", model);
            }
        }
        public ActionResult DangXuat()
        {
            Session.Clear();   
            Session.Abandon(); 
            return RedirectToAction("TrangChu", "Home");
        }

        [HttpPost]
        public ActionResult XuLyDangKy(DangKy model)
        {
            if (ModelState.IsValid)
            {
                var existingUser = db.TAIKHOANs.FirstOrDefault(tk => tk.EMAIL_TK == model.Email);
                if (existingUser != null)
                {
                    ModelState.AddModelError("Email", "Email này đã được đăng ký.");
                    return View("DangKy", model);
                }

                TAIKHOAN newUser = new TAIKHOAN();

                newUser.MATK = GenerateNewMATK();

                newUser.EMAIL_TK = model.Email;
                newUser.MATKHAU = MySecurity.HashMD5(model.Password);
                newUser.LOAI_TAIKHOAN = "KhachHang";

                try
                {
                    db.TAIKHOANs.Add(newUser);
                    db.SaveChanges();

                    Session["UserID"] = newUser.MATK;
                    Session["UserEmail"] = newUser.EMAIL_TK;
                    Session["AccountType"] = "Customer";

                    return RedirectToAction("ThongTinTaiKhoan", "TaiKhoan");
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", "Lỗi CSDL: " + ex.Message);
                }
            }

            return View("DangKy", model);
        }

        [HttpGet]
        public ActionResult ThongTinTaiKhoan()
        {
            if (Session["UserID"] == null) return RedirectToAction("DangNhap");

            string matk = Session["UserID"].ToString();
            TAIKHOAN User = db.TAIKHOANs.FirstOrDefault(tk => tk.MATK == matk);

            KHACHHANG Customer = null;
            if (User.MAKH != null)
            {
                Customer = db.KHACHHANGs.FirstOrDefault(kh => kh.MAKH == User.MAKH);
            }

            if (Customer == null)
            {
                return View(new KHACHHANG());
            }
            return View(Customer);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ThongTinTaiKhoan(KHACHHANG model)
        {
            if (Session["UserID"] == null) return RedirectToAction("DangNhap");

            string matk = Session["UserID"].ToString();
            TAIKHOAN User = db.TAIKHOANs.FirstOrDefault(tk => tk.MATK == matk);

            KHACHHANG Customer = null;
            if (User.MAKH != null)
            {
                Customer = db.KHACHHANGs.FirstOrDefault(kh => kh.MAKH == User.MAKH);
            }

            if (Customer == null)
            {
                Customer = new KHACHHANG();
                Customer.MAKH = GenerateMaKH(); 

                Customer.TENKH = model.TENKH;
                Customer.SDT_KH = model.SDT_KH;
                Customer.DIACHI_KH = model.DIACHI_KH;
                Customer.EMAIL_KH = User.EMAIL_TK;

                db.KHACHHANGs.Add(Customer);

                User.MAKH = Customer.MAKH;

                db.SaveChanges();
            }
            else
            {
                Customer.TENKH = model.TENKH;
                Customer.SDT_KH = model.SDT_KH;
                Customer.DIACHI_KH = model.DIACHI_KH;

                db.SaveChanges();
            }

            Session["UserName"] = Customer.TENKH; 
            return RedirectToAction("TrangChu", "Home");
        }

        public ActionResult LichSuDonHang()
        {
            if (Session["UserID"] == null) return RedirectToAction("DangNhap", "TaiKhoan");

            string matk = Session["UserID"].ToString();
            var taiKhoan = db.TAIKHOANs.FirstOrDefault(tk => tk.MATK == matk);

            if (taiKhoan == null || taiKhoan.MAKH == null)
            {
                return View(new List<HOADON>());
            }

            var listDonHang = db.HOADONs.Where(hd => hd.MAKH == taiKhoan.MAKH)
                                       .OrderByDescending(hd => hd.NGAYLAP).ToList();
            return View(listDonHang);
        }

        public ActionResult ChiTietDonHang(string id)
        {
            if (Session["UserID"] == null) return RedirectToAction("DangNhap", "TaiKhoan");

            var donHang = db.HOADONs.Find(id);
            if (donHang == null) return HttpNotFound();

            string matk = Session["UserID"].ToString();
            var taiKhoan = db.TAIKHOANs.FirstOrDefault(tk => tk.MATK == matk);

            if (taiKhoan == null || donHang.MAKH != taiKhoan.MAKH)
            {
                return RedirectToAction("LichSuDonHang");
            }

            return View(donHang);
        }


        private string GenerateNewMATK()
        {
            var lastMATK = db.TAIKHOANs
                .Where(t => t.MATK.StartsWith("TK_KH"))
                .OrderByDescending(t => t.MATK)
                .Select(t => t.MATK)
                .FirstOrDefault();

            if (string.IsNullOrEmpty(lastMATK))
            {
                return "TK_KH001";
            }

            string numPart = lastMATK.Substring(5);

            if (int.TryParse(numPart, out int id))
            {
                int newId = id + 1;
                return "TK_KH" + newId.ToString("D3");
            }

            throw new Exception("Lỗi định dạng mã tài khoản trong cơ sở dữ liệu.");
        }

        private string GenerateMaKH()
        {
            var lastKH = db.KHACHHANGs
                        .OrderByDescending(kh => kh.MAKH)
                        .FirstOrDefault(kh => kh.MAKH.StartsWith("KH"));

            if (lastKH == null)
                return "KH001";

            string lastNumberStr = lastKH.MAKH.Substring(2);
            int lastNumber = int.Parse(lastNumberStr);

            int nextNumber = lastNumber + 1;

            return String.Format("KH{0:000}", nextNumber);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                db.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}