using _08_WebsiteMuaBanMayTinh.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace _08_WebsiteMuaBanMayTinh.Controllers
{
    public class GioHangController : Controller
    {
        QL_BANMTEntities db = new QL_BANMTEntities();

        public List<ItemGioHang> LayGioHang()
        {
            List<ItemGioHang> lstGioHang = Session["GioHang"] as List<ItemGioHang>;
            if (lstGioHang == null)
            {
                lstGioHang = new List<ItemGioHang>();
                Session["GioHang"] = lstGioHang;
            }
            return lstGioHang;
        }

        public ActionResult ThemGioHang(string iMaSP)
        {
            List<ItemGioHang> lstGioHang = LayGioHang();
            ItemGioHang sanPham = lstGioHang.FirstOrDefault(n => n.iMaSP == iMaSP);

            var spCheck = db.SANPHAMs.FirstOrDefault(s=>s.MASP == iMaSP);
            if (spCheck == null) return RedirectToAction("TrangChu", "Home");

            int soLuongHienTai = (sanPham == null) ? 0 : sanPham.iSoLuong;

            if (sanPham == null)
            {
                sanPham = new ItemGioHang(iMaSP);
                lstGioHang.Add(sanPham);
            }
            else
            {
                if (sanPham.iSoLuong < 10)
                {
                    sanPham.iSoLuong++;
                }
            }

            if (Session["UserID"] != null)
            {
                try
                {
                    string maTK = Convert.ToString(Session["UserID"]);
                    var ghDB = db.GIOHANGs.FirstOrDefault(g => g.MATK == maTK && g.MASP == iMaSP);

                    if (ghDB == null)
                    {
                        GIOHANG moi = new GIOHANG();
                        moi.MATK = maTK;
                        moi.MASP = iMaSP;
                        moi.SOLUONG = 1;
                        moi.NGAYTHEM = DateTime.Now;
                        db.GIOHANGs.Add(moi);
                    }
                    else
                    {
                        if (ghDB.SOLUONG < 10)
                        {
                            ghDB.SOLUONG = (ghDB.SOLUONG ?? 0) + 1;
                        }
                    }
                    db.SaveChanges();
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine("Lỗi lưu giỏ hàng: " + ex.Message);
                }
            }
            return RedirectToAction("TrangChu", "Home");
        }

        private int TongSoLuong()
        {
            int iTongSoLuong = 0;
            List<ItemGioHang> lstGioHang = Session["GioHang"] as List<ItemGioHang>;
            if (lstGioHang != null)
            {
                iTongSoLuong = lstGioHang.Sum(n => n.iSoLuong);
            }
            return iTongSoLuong;
        }

        private double TongTien()
        {
            double dTongTien = 0;
            List<ItemGioHang> lstGioHang = Session["GioHang"] as List<ItemGioHang>;
            if (lstGioHang != null)
            {
                dTongTien = lstGioHang.Sum(n => n.dThanhTien);
            }
            return dTongTien;
        }

        public ActionResult GioHang()
        {
            List<ItemGioHang> lstGioHang = LayGioHang();
            ViewBag.TongSoLuong = TongSoLuong();
            ViewBag.TongTien = TongTien();

            return View(lstGioHang);
        }

        [HttpPost]
        public ActionResult CapNhatGioHang(string iMaSP, int txtSoLuong)
        {
            if (txtSoLuong < 1) txtSoLuong = 1;
            if (txtSoLuong > 10) txtSoLuong = 10; 

            List<ItemGioHang> lstGioHang = LayGioHang();

            ItemGioHang sanPham = lstGioHang.SingleOrDefault(n => n.iMaSP == iMaSP);

            if (sanPham != null)
            {
                sanPham.iSoLuong = txtSoLuong;

                Session["GioHang"] = lstGioHang;
                if (Session["UserID"] != null)
                {
                    try
                    {
                        string maTK = Convert.ToString(Session["UserID"]);
                        var ghDB = db.GIOHANGs.FirstOrDefault(g => g.MATK == maTK && g.MASP == iMaSP);
                        if (ghDB != null)
                        {
                            ghDB.SOLUONG = txtSoLuong;
                            db.SaveChanges(); 
                        }
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine("Lỗi cập nhật SQL: " + ex.Message);
                    }
                }
            }

            return RedirectToAction("GioHang");
        }

        public ActionResult XoaGioHang(string iMaSP)
        {
            List<ItemGioHang> lstGioHang = LayGioHang();
            ItemGioHang sanPham = lstGioHang.SingleOrDefault(n => n.iMaSP == iMaSP);

            if (sanPham != null)
            {
                lstGioHang.Remove(sanPham);

                if (Session["UserID"] != null)
                {
                    try
                    {
                        string maTK = Convert.ToString(Session["UserID"]);
                        var ghDB = db.GIOHANGs.FirstOrDefault(g => g.MATK == maTK && g.MASP == iMaSP);

                        if (ghDB != null)
                        {
                            db.GIOHANGs.Remove(ghDB);
                            db.SaveChanges();
                        }
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine("Lỗi xóa DB: " + ex.Message);
                    }
                }
            }

            return RedirectToAction("GioHang");
        }

        public ActionResult DatHang()
        {
            if (Session["UserID"] == null)
            {
                return RedirectToAction("DangNhap", "TaiKhoan", new { returnUrl = Url.Action("DatHang", "GioHang") });
            }

            string maTK = Session["UserID"].ToString();
            var taiKhoan = db.TAIKHOANs.FirstOrDefault(tk => tk.MATK == maTK);

            // Tìm khách hàng
            var khachHang = db.KHACHHANGs.FirstOrDefault(kh => kh.MAKH == taiKhoan.MAKH);

            if (khachHang == null || string.IsNullOrEmpty(khachHang.TENKH) || string.IsNullOrEmpty(khachHang.DIACHI_KH) || string.IsNullOrEmpty(khachHang.SDT_KH))
            {
                TempData["ThongBao"] = "Vui lòng cập nhật đầy đủ thông tin (Tên, Địa chỉ, SĐT) để giao hàng.";
                return RedirectToAction("ThongTinTaiKhoan", "TaiKhoan");
            }

            List<ItemGioHang> lstGioHang = LayGioHang();
            if (lstGioHang == null || lstGioHang.Count == 0)
            {
                return RedirectToAction("TrangChu", "Home");
            }

            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {
                    HOADON ddh = new HOADON();
                    ddh.MAHD = GenerateMAHD();
                    ddh.MAKH = khachHang.MAKH;
                    ddh.NGAYLAP = DateTime.Now;
                    ddh.TRANGTHAITT = "Đã đặt";
                    ddh.TONGTIEN_HD = (decimal)TongTien();
                    ddh.MANV = null;

                    db.HOADONs.Add(ddh);

                    foreach (var item in lstGioHang)
                    {
                        CHITIETHOADON cthd = new CHITIETHOADON();
                        cthd.MAHD = ddh.MAHD;
                        cthd.MASP = item.iMaSP;
                        cthd.SOLUONGSP_HD = item.iSoLuong.ToString();
                        cthd.THANHTIEN = (decimal)item.dThanhTien;

                        db.CHITIETHOADONs.Add(cthd);

                        var sp = db.SANPHAMs.FirstOrDefault(s => s.MASP == item.iMaSP);
                        if (sp != null)
                        {
                            if (sp.SOLUONGTON < item.iSoLuong)
                            {
                                throw new Exception(String.Format("Sản phẩm {0} không đủ số lượng tồn.", sp.TENSP));
                            }

                            sp.SOLUONGTON -= item.iSoLuong;
                        }
                    }

                    var cartInDb = db.GIOHANGs.Where(g => g.MATK == maTK).ToList();
                    db.GIOHANGs.RemoveRange(cartInDb);

                    db.SaveChanges();
                    transaction.Commit();

                    Session["GioHang"] = null;

                    return RedirectToAction("DatHangThanhCong");
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    ViewBag.ThongBao = "Lỗi đặt hàng: " + ex.Message;
                    ViewBag.TongTien = TongTien();
                    ViewBag.TongSoLuong = TongSoLuong();
                    return View("GioHang", lstGioHang);
                }
            }
        }

        public ActionResult DatHangThanhCong()
        {
            return View();
        }

        private string GenerateMAHD()
        {
            var listMaHD = db.HOADONs.Select(x => x.MAHD).ToList();
            if (listMaHD.Count == 0) return "HD00001";

            int maxSo = 0;
            foreach (var ma in listMaHD)
            {
                int so;
                if (ma.StartsWith("HD") && int.TryParse(ma.Substring(2), out so))
                {
                    if (so > maxSo) maxSo = so;
                }
            }
            return "HD" + (++maxSo).ToString("00000");
        }
    }
}