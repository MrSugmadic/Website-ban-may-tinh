using _08_WebsiteMuaBanMayTinh.Models;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Data.Entity.Infrastructure;
using System.Data.Entity.Validation;
using System.IO;
using System.Linq;
using System.Net;
using System.Web;
using System.Web.Helpers;
using System.Web.Mvc;

namespace _08_WebsiteMuaBanMayTinh.Controllers
{
    public class AdminController : Controller
    {
        QL_BANMTEntities db = new QL_BANMTEntities();
        public ActionResult TrangAdmin(int? thang, int? nam)
        {
            int currentMonth = thang ?? DateTime.Now.Month;
            int currentYear = nam ?? DateTime.Now.Year;

            ViewBag.Thang = currentMonth;
            ViewBag.Nam = currentYear;

            var listHoaDonTrongThang = db.HOADONs
                .Where(n => n.NGAYLAP.Value.Month == currentMonth && n.NGAYLAP.Value.Year == currentYear)
                .ToList();

            decimal doanhThu = listHoaDonTrongThang.Sum(n => (decimal?)n.TONGTIEN_HD) ?? 0;

            int soDonHang = listHoaDonTrongThang.Count;

            int soKhachHang = listHoaDonTrongThang.Select(n => n.MAKH).Distinct().Count();

            var listMaHD = listHoaDonTrongThang.Select(n => n.MAHD).ToList();

            var listChiTiet = db.CHITIETHOADONs
                .Where(ct => listMaHD.Contains(ct.MAHD))
                .ToList();

            int soSPBanRa = 0;
            foreach (var item in listChiTiet)
            {
                int sl = 0;
                int.TryParse(item.SOLUONGSP_HD, out sl);
                soSPBanRa += sl;
            }

            ViewBag.TongDoanhThu = doanhThu;
            ViewBag.SoDonHang = soDonHang;
            ViewBag.SoSanPhamBanRa = soSPBanRa;
            ViewBag.SoKhachHang = soKhachHang;
            ViewBag.DonHangMoi = listHoaDonTrongThang.OrderByDescending(n => n.NGAYLAP).Take(5).ToList();

            return View();
        }
        public ActionResult ThongKeSanPham(int? thang, int? nam)
        {
            int currentMonth = thang ?? DateTime.Now.Month;
            int currentYear = nam ?? DateTime.Now.Year;

            var listMaHD = db.HOADONs
                .Where(n => n.NGAYLAP.Value.Month == currentMonth && n.NGAYLAP.Value.Year == currentYear)
                .Select(n => n.MAHD)
                .ToList();


            List<CHITIETHOADON> listChiTiet = db.CHITIETHOADONs
                .Where(ct => listMaHD.Contains(ct.MAHD))
                .ToList();

            int tongSoLuongCaThang = 0;

            ViewBag.Thang = currentMonth;
            ViewBag.Nam = currentYear;
            ViewBag.TongSoLuongDaBan = tongSoLuongCaThang;
            ViewBag.DanhSachSP = listChiTiet;

            return View();
        }
        public ActionResult QL_DonHang(string maKhachHang, string maDonHang, string trangThai)
        {
            var listDH = db.HOADONs.AsQueryable();

            if (!string.IsNullOrEmpty(maKhachHang))
            {
                listDH = listDH.Where(n => n.MAKH.Contains(maKhachHang));
                ViewBag.MaKhachHang = maKhachHang;
            }

            if (!string.IsNullOrEmpty(maDonHang))
            {
                listDH = listDH.Where(n => n.MAHD.Contains(maDonHang));
                ViewBag.MaDonHang = maDonHang;
            }

            if (!string.IsNullOrEmpty(trangThai) && trangThai != "all")
            {
                listDH = listDH.Where(n => n.TRANGTHAITT == trangThai);
                ViewBag.TrangThaiSelected = trangThai;
            }
            else
            {
                ViewBag.TrangThaiSelected = "all";
            }

            ViewBag.TrangThaiList = new List<string> { "Đã đặt", "Đã thanh toán", "Đang giao", "Đã hủy" };

            var resultList = listDH.OrderByDescending(n => n.NGAYLAP).ToList();
            return View(resultList);
        }

        [HttpPost]
        public ActionResult CapNhatTrangThaiDonHang(string maDonHang, string newStatus)
        {
            if (string.IsNullOrEmpty(maDonHang) || string.IsNullOrEmpty(newStatus))
            {
                return RedirectToAction("QL_DonHang");
            }

            string trimmedMaDonHang = maDonHang.Trim();
            var donHang = db.HOADONs.Find(trimmedMaDonHang);

            if (donHang == null)
            {
                return RedirectToAction("QL_DonHang");
            }

            string oldStatus = donHang.TRANGTHAITT;
            donHang.TRANGTHAITT = newStatus;
            string maTK = (Session["UserID"] != null) ? Session["UserID"].ToString() : null;
            donHang.MANV = null;

            if (!string.IsNullOrEmpty(maTK))
            {
                var taiKhoan = db.TAIKHOANs.FirstOrDefault(tk => tk.MATK == maTK);
                if (taiKhoan != null && !string.IsNullOrEmpty(taiKhoan.MANV))
                {
                    var nvCheck = db.NHANVIENs.Find(taiKhoan.MANV);
                    if (nvCheck != null)
                    {
                        donHang.MANV = taiKhoan.MANV;
                    }
                }
            }
            try
            {
                if (newStatus == "Đã hủy" && oldStatus != "Đã hủy")
                {
                    var chiTiet = db.CHITIETHOADONs.Where(ct => ct.MAHD == trimmedMaDonHang).ToList();
                    foreach (var item in chiTiet)
                    {
                        var sp = db.SANPHAMs.Find(item.MASP);
                        if (sp != null)
                        {
                            int soLuongHuy = 0;
                            if (int.TryParse(item.SOLUONGSP_HD, out soLuongHuy))
                            {
                                sp.SOLUONGTON = (sp.SOLUONGTON ?? 0) + soLuongHuy;
                            }
                        }
                    }
                }

                db.SaveChanges();
            }
            catch (Exception ex)
            {
                string msg = ex.Message;
                if (ex.InnerException != null)
                {
                    msg += " | Chi tiết: " + ex.InnerException.Message;
                    if (ex.InnerException.InnerException != null)
                    {
                        msg += " | Gốc rễ: " + ex.InnerException.InnerException.Message;
                    }
                }
                ViewBag.Error = "Lỗi hệ thống: " + msg;
            }

            return RedirectToAction("QL_DonHang");
        }
        public ActionResult ChiTietDonHang(string id)
        {
            var donHang = db.HOADONs.Find(id);
            if (donHang == null) return HttpNotFound();

            return View(donHang);
        }
        public ActionResult AD_QLSP()
        {
            var QLSP = db.SANPHAMs.ToList();
            return View(QLSP);
        }
        public ActionResult AD_QLKH()
        {
            var QLKH = db.KHACHHANGs.ToList();
            return View(QLKH);
        }
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                db.Dispose();
            }
            base.Dispose(disposing);
        }
        public ActionResult Create_SP()
        {
            ViewBag.MANCC = new SelectList(db.NHACUNGCAPs, "MANCC", "TENNCC");
            ViewBag.MALOAI = new SelectList(db.LOAISANPHAMs, "MALOAI", "TENLOAI");
            ViewBag.MANSX = new SelectList(db.NHASANXUAs, "MANSX", "TENNSX");
            ViewBag.MAPNH = new SelectList(db.PHIEUNHAPHANGs, "MAPNH", "MAPNH");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create_SP(SANPHAM sanpham, HttpPostedFileBase ImageFile)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    sanpham.MASP = GenerateMASP();
                    var anh = new DANHSACHANH
                    {
                        MADSA = GenerateMADSA(),
                        MASP = sanpham.MASP
                    };

                    var cng = new CAPNHATGIA
                    {
                        NGAYCN = DateTime.Now,
                        DONGIA_CN = sanpham.DONGIA_SP
                    };

                    string uniqueFileName = "no-image.jpg"; 

                    if (ImageFile != null && ImageFile.ContentLength > 0)
                    {
                        var allowedTypes = new[] { ".jpg", ".jpeg", ".png", ".gif" };
                        var extension = Path.GetExtension(ImageFile.FileName).ToLower();

                        if (!allowedTypes.Contains(extension))
                        {
                            ModelState.AddModelError("", "Chỉ chấp nhận file ảnh (.jpg, .png, .gif)");
                            return View(sanpham);
                        }

                        uniqueFileName = Guid.NewGuid().ToString("N") + extension;

                        var uploadDir = Server.MapPath("~/Content/HinhAnhPhongVu/");
                        var filePath = Path.Combine(uploadDir, uniqueFileName);

                        if (!Directory.Exists(uploadDir))
                            Directory.CreateDirectory(uploadDir);

                        ImageFile.SaveAs(filePath);
                    }

                    anh.TENANH = uniqueFileName;

                    sanpham.NGAYCN = cng.NGAYCN;

                    db.DANHSACHANHs.Add(anh);
                    db.CAPNHATGIAs.Add(cng);
                    db.SANPHAMs.Add(sanpham);
                    db.SaveChanges();

                    return RedirectToAction("AD_QLSP", "Admin");
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", "Lỗi khi lưu sản phẩm: " + ex.Message);
                }
            }

            return View(sanpham);
        }
        private string GenerateMASP()
        {
            var lastSP = db.SANPHAMs
                .OrderByDescending(p => p.MASP)
                .FirstOrDefault();

            if (lastSP == null)
                return "SP001";

            string lastCode = lastSP.MASP; 
            int number = int.Parse(lastCode.Substring(2));
            return String.Format("SP{0:000}", ++number);
        }

        private string GenerateMADSA()
        {
            var lastPNH = db.DANHSACHANHs
                .OrderByDescending(p => p.MADSA)
                .FirstOrDefault();

            if (lastPNH == null)
                return "DSA001";

            string lastCode = lastPNH.MADSA;
            int number = int.Parse(lastCode.Substring(3));
            ++number;
            return "DSA" + number.ToString("D3");
        }

        public ActionResult Edit_SP(string id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            SANPHAM sanPham = db.SANPHAMs.Find(id);

            if (sanPham == null)
            {
                return HttpNotFound();
            }
            ViewBag.MALOAI = new SelectList(db.LOAISANPHAMs, "MALOAI", "TENLOAI", sanPham.MALOAI);
            ViewBag.MANCC = new SelectList(db.NHACUNGCAPs, "MANCC", "TENNCC", sanPham.MANCC);
            ViewBag.MANSX = new SelectList(db.NHASANXUAs, "MANSX", "TENNSX", sanPham.MANSX);

            return View(sanPham);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit_SP(SANPHAM sanPham)
        {
            if (ModelState.IsValid)
            {
                var sanPhamInDb = db.SANPHAMs.Find(sanPham.MASP);
                if (sanPhamInDb == null)
                {
                    return HttpNotFound();
                }
                sanPhamInDb.TENSP = sanPham.TENSP;
                sanPhamInDb.DONVT = sanPham.DONVT;
                sanPhamInDb.SOLUONGTON = sanPham.SOLUONGTON;
                sanPhamInDb.DONGIA_SP = sanPham.DONGIA_SP;
                sanPhamInDb.MALOAI = sanPham.MALOAI;
                sanPhamInDb.MANCC = sanPham.MANCC;
                sanPhamInDb.MANSX = sanPham.MANSX;

                db.SaveChanges();

                return RedirectToAction("AD_QLSP", "Admin");
            }

            var allErrors = ModelState.Values
                                      .SelectMany(v => v.Errors)
                                      .Select(e => e.ErrorMessage);
            foreach (var error in allErrors)
            {
                System.Diagnostics.Debug.WriteLine(error);
            }
            ViewBag.MALOAI = new SelectList(db.LOAISANPHAMs, "MALOAI", "TENLOAI", sanPham.MALOAI);
            ViewBag.MANCC = new SelectList(db.NHACUNGCAPs, "MANCC", "TENNCC", sanPham.MANCC);
            ViewBag.MANSX = new SelectList(db.NHASANXUAs, "MANSX", "TENNSX", sanPham.MANSX);
            return View(sanPham);
        }
        public ActionResult Details_SP(string id)
        {
            var Details_sp = db.SANPHAMs.Where(m => m.MASP == id).FirstOrDefault();
            return View(Details_sp);
        }
        public ActionResult Delete_SP(string id)
        {
            var D_sp = db.SANPHAMs.FirstOrDefault(s => s.MASP == id);
            return View(D_sp);
        }
        [HttpPost, ActionName("Delete_SP")]

        public ActionResult Delete_SP(string id, FormCollection collection)
        {
            SANPHAM sanPham = db.SANPHAMs.Find(id);
            if (sanPham == null)
            {
                return HttpNotFound();
            }
            try
            {

                var dsAnh = db.DANHSACHANHs.Where(a => a.MASP == id);
                db.DANHSACHANHs.RemoveRange(dsAnh);

                var moTa = db.MOTAs.SingleOrDefault(m => m.MASP == id);
                if (moTa != null)
                {
                    db.MOTAs.Remove(moTa);
                }

                db.SANPHAMs.Remove(sanPham);


                db.SaveChanges();


                return RedirectToAction("AD_QLSP", "Admin");
            }
            catch (DbUpdateException ex)
            {

                ViewBag.ErrorMessage = "Lỗi Khóa Ngoại! Không thể xóa sản phẩm này. " +
                                       "Có thể sản phẩm đã có trong [Chi Tiết Đơn Hàng] của khách." + ex.Message;


                return View("Delete_SP", sanPham);
            }
            catch (Exception ex)
            {

                ViewBag.ErrorMessage = "Đã xảy ra lỗi: " + ex.Message;
                return View("Delete_SP", sanPham);
            }
        }

        public ActionResult AD_QLTK()
        {
            var QLTK = db.TAIKHOANs.ToList();
            return View(QLTK);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult AD_DoiLoaiTaiKhoan(string matk, string loaiMoi)
        {
            var tk = db.TAIKHOANs.FirstOrDefault(taikhoan=>taikhoan.MATK == matk);
            if (tk == null)
            {
                TempData["Error"] = "Không tìm thấy tài khoản!";
                return RedirectToAction("AD_QLTK");
            }

            tk.LOAI_TAIKHOAN = loaiMoi;

            db.Entry(tk).State = EntityState.Modified;
            db.SaveChanges();

            TempData["Success"] = "Đổi loại tài khoản thành công!";
            return RedirectToAction("AD_QLTK");
        }
        public ActionResult SuaTaiKhoan(string matk)
        {
            if (string.IsNullOrEmpty(matk))
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            var taiKhoan = db.TAIKHOANs
                .Include(t => t.NHANVIEN)
                .FirstOrDefault(t => t.MATK == matk);

            if (taiKhoan == null)
                return HttpNotFound();
            LoadDanhSachNhanVienChoDropdown(taiKhoan.MATK, taiKhoan.MANV);

            return View(taiKhoan);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult SuaTaiKhoan(TAIKHOAN model, string matKhauMoi, string manvMoi)
        {
            if (ModelState.IsValid)
            {
                var tkInDb = db.TAIKHOANs.Find(model.MATK);
                if (tkInDb == null) return HttpNotFound();

                try
                {
                    tkInDb.EMAIL_TK = model.EMAIL_TK.Trim();

                    if (!string.IsNullOrWhiteSpace(matKhauMoi))
                    {
                        tkInDb.MATKHAU = MySecurity.HashMD5(matKhauMoi);
                    }

                    string manvCu = tkInDb.MANV;

                    if (string.IsNullOrEmpty(manvMoi))
                    {
                        tkInDb.MANV = null;
                        tkInDb.LOAI_TAIKHOAN = "KhachHang";
                    }
                    else if (manvMoi != manvCu) 
                    {
                        var nhanVien = db.NHANVIENs.Find(manvMoi);
                        if (nhanVien == null)
                        {
                            ModelState.AddModelError("manvMoi", "Mã nhân viên không tồn tại!");
                            LoadDanhSachNhanVienChoDropdown(model.MATK, model.MANV);
                            return View(model);
                        }

                        bool daDuocGan = db.TAIKHOANs.Any(t => t.MANV == manvMoi && t.MATK != model.MATK);
                        if (daDuocGan)
                        {
                            ModelState.AddModelError("manvMoi", "Nhân viên này đã được gán cho tài khoản khác!");
                            goto LoadDropdown;
                        }

                        tkInDb.MANV = manvMoi;
                        tkInDb.LOAI_TAIKHOAN = nhanVien.MACV == "CV01" ? "Admin" : "NhanVien";
                    }

                    db.SaveChanges();
                    TempData["Success"] = "Cập nhật tài khoản thành công!";
                    return RedirectToAction("AD_QLTK");
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", "Lỗi hệ thống: " + ex.Message);
                }
            }

        LoadDropdown:
            LoadDanhSachNhanVienChoDropdown(model.MATK, model.MANV);
            return View(model);
        }

        private void LoadDanhSachNhanVienChoDropdown(string matkHienTai, string manvHienTai)
        {
            var dsNhanVien = db.NHANVIENs
                .Select(nv => new
                {
                    nv.MANV,
                    TenHienThi = nv.MANV + " - " + nv.TENNV,
                    DaDuocGan = db.TAIKHOANs.Any(tk => tk.MANV == nv.MANV && tk.MATK != matkHienTai)
                })
                .AsEnumerable()
                .Where(x => !x.DaDuocGan)
                .Select(x => new SelectListItem
                {
                    Value = x.MANV,
                    Text = x.TenHienThi,
                    Selected = x.MANV == manvHienTai
                })
                .ToList();

            dsNhanVien.Insert(0, new SelectListItem
            {
                Value = "",
                Text = "-- Không gán nhân viên --",
                Selected = string.IsNullOrEmpty(manvHienTai)
            });

            ViewBag.DSNhanVien = dsNhanVien;
        }

        public ActionResult AD_ThemTaiKhoanNhanVien()
        {
            ViewBag.MACV = new SelectList(db.CHUCVUs, "MACV", "TENCV");
            return View();
        }

        [HttpPost]
        public ActionResult AD_ThemTaiKhoanNhanVien(NHANVIEN nv, string email, string matkhau)
        {
            if (ModelState.IsValid)
            {
                string maNV = "NV" + (db.NHANVIENs.Count() + 1).ToString("D3");

                nv.MANV = maNV;

                db.NHANVIENs.Add(nv);
                db.SaveChanges();

                var tk = new TAIKHOAN
                {
                    MATK = "TK" + DateTime.Now.ToString("yyyyMMddHHmmss"),
                    MANV = maNV,
                    EMAIL_TK = email,
                    MATKHAU = MySecurity.HashMD5(matkhau),
                    LOAI_TAIKHOAN = nv.MACV == "CV01" ? "Admin" : "NhanVien" 
                };

                db.TAIKHOANs.Add(tk);
                db.SaveChanges();

                TempData["Success"] = "Thêm nhân viên và tài khoản thành công!";
                return RedirectToAction("AD_QLTK");
            }

            ViewBag.MACV = new SelectList(db.CHUCVUs, "MACV", "TENCV");
            return View(nv);
        }

        public ActionResult AD_CapNhatNhanVien(string manv)
        {
            var nv = db.NHANVIENs.Find(manv);
            if (nv == null) return HttpNotFound();

            ViewBag.MACV = new SelectList(db.CHUCVUs, "MACV", "TENCV", nv.MACV);
            return View(nv);
        }

        [HttpPost]
        public ActionResult AD_CapNhatNhanVien(NHANVIEN nv, string emailMoi)
        {
            if (ModelState.IsValid)
            {
                db.Entry(nv).State = EntityState.Modified;

                var tk = db.TAIKHOANs.FirstOrDefault(t => t.MANV == nv.MANV);
                if (tk != null && !string.IsNullOrEmpty(emailMoi))
                {
                    tk.EMAIL_TK = emailMoi;
                }
                if (tk != null)
                {
                    tk.LOAI_TAIKHOAN = nv.MACV == "CV01" ? "Admin" : "NhanVien";
                }
                db.SaveChanges();
                TempData["Success"] = "Cập nhật nhân viên thành công!";
                return RedirectToAction("AD_QLTK");
            }

            ViewBag.MACV = new SelectList(db.CHUCVUs, "MACV", "TENCV", nv.MACV);
            return View(nv);
        }
        public ActionResult AD_XoaTaiKhoan(string matk)
        {
            if (string.IsNullOrEmpty(matk))
                return HttpNotFound();

            var tk = db.TAIKHOANs.Find(matk);
            if (tk == null)
                return HttpNotFound();

            if (tk.MATK == Session["MATK"].ToString())
            {
                return RedirectToAction("AD_QLTK");
            }

            return View(tk);
        }

        [HttpPost, ActionName("AD_XoaTaiKhoan")]
        [ValidateAntiForgeryToken]
        public ActionResult XoaTaiKhoanConfirmed(string matk)
        {
            var tk = db.TAIKHOANs.Find(matk);
            if (tk == null)
            {
                return RedirectToAction("AD_QLTK");
            }

            if (tk.MATK == Session["MATK"].ToString())
            {
                return RedirectToAction("AD_QLTK");
            }

            try
            {
                string email = tk.EMAIL_TK;

                if (!string.IsNullOrEmpty(tk.MANV))
                {
                    var nhanVien = db.NHANVIENs.Find(tk.MANV);
                    if (nhanVien != null)
                        db.NHANVIENs.Remove(nhanVien);
                }

                db.TAIKHOANs.Remove(tk);
                db.SaveChanges();

            }
            catch
            {
                return RedirectToAction("AD_QLTK");
            }

            return RedirectToAction("AD_QLTK");
        }
        public ActionResult Mota_SP(string id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }

            var moTa = db.MOTAs.SingleOrDefault(m => m.MASP == id);

            var sanPham = db.SANPHAMs.Find(id);

            if (sanPham == null)
            {
                return HttpNotFound();
            }

            if (moTa == null)
            {
                moTa = new MOTA
                {
                    MASP = id, 
                };
            }

            ViewBag.TenSP = sanPham.TENSP;

            return View(moTa);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Mota_SP(MOTA moTa)
        {
            if (ModelState.IsValid)
            {
                var existingMota = db.MOTAs.SingleOrDefault(m => m.MASP == moTa.MASP);

                if (existingMota != null)
                {
                    try
                    {
                        existingMota.RAM = moTa.RAM;
                        existingMota.CPU = moTa.CPU;
                        existingMota.ROM = moTa.ROM;
                        existingMota.MANHINH = moTa.MANHINH;
                        existingMota.VGA = moTa.VGA;
                        existingMota.KHAC = moTa.KHAC;

                        db.SaveChanges();
                        TempData["SuccessMessage"] = "Cập nhật mô tả sản phẩm thành công!";
                    }
                    catch (Exception ex)
                    {
                        ModelState.AddModelError("", "Lỗi khi cập nhật mô tả: " + ex.Message);
                    }
                }
                else
                {
                    try
                    {
                        moTa.MAMT = GenerateMAMT(); 
                        db.MOTAs.Add(moTa);
                        db.SaveChanges();
                        TempData["SuccessMessage"] = "Thêm mô tả sản phẩm thành công!";
                    }
                    catch (Exception ex)
                    {
                        ModelState.AddModelError("", "Lỗi khi thêm mô tả mới: " + ex.Message);
                    }
                }

                if (ModelState.IsValid)
                {
                    return RedirectToAction("AD_QLSP"); 
                }
            }
            var sanPham = db.SANPHAMs.Find(moTa.MASP);
            ViewBag.TenSP = sanPham.TENSP;
            return View(moTa);
        }

        private string GenerateMAMT()
        {
            var lastMT = db.MOTAs
                .OrderByDescending(p => p.MAMT)
                .FirstOrDefault();

            if (lastMT == null)
                return "MT001"; 

            string lastCode = lastMT.MAMT;
            int number;
            try
            {
                number = int.Parse(lastCode.Substring(2));
            }
            catch
            {
                return "MT" + DateTime.Now.Ticks.ToString("D3");
            }
            ++number;
            return "MT" + number.ToString("D3");
        }

        public ActionResult AD_QLNV()
        {
            var QLNV = db.NHANVIENs.ToList();
            return View(QLNV);
        }
        private string GenerateMANV()
        {
            var lastNV = db.NHANVIENs
                .OrderByDescending(p => p.MANV)
                .FirstOrDefault();

            if (lastNV == null)
                return "NV001";

            string lastCode = lastNV.MANV;
            int number;
            try
            {
                number = int.Parse(lastCode.Substring(2));
            }
            catch
            {
                return "NV" + DateTime.Now.Ticks.ToString("D3");
            }
            ++number;
            return "NV" + number.ToString("D3");
        }

        public ActionResult Create_NV()
        {
            ViewBag.MACV = new SelectList(db.CHUCVUs, "MACV", "TENCV");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create_NV(NHANVIEN nhanVien)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    nhanVien.MANV = GenerateMANV();

                    db.NHANVIENs.Add(nhanVien);
                    db.SaveChanges();

                    return RedirectToAction("AD_QLNV");
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", "Lỗi khi thêm nhân viên: " + ex.Message);
                }
            }
            ViewBag.MACV = new SelectList(db.CHUCVUs, "MACV", "TENCV", nhanVien.MACV);
            return View(nhanVien);
        }

        public ActionResult Edit_NV(string id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }

            NHANVIEN nhanVien = db.NHANVIENs.Find(id);

            if (nhanVien == null)
            {
                return HttpNotFound();
            }


            ViewBag.MACV = new SelectList(db.CHUCVUs, "MACV", "TENCV", nhanVien.MACV);

            return View(nhanVien);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit_NV(NHANVIEN nhanVien)
        {
            if (ModelState.IsValid)
            {
                var nhanVienInDb = db.NHANVIENs.Find(nhanVien.MANV);

                if (nhanVienInDb == null)
                {
                    return HttpNotFound();
                }
                nhanVienInDb.MACV = nhanVien.MACV;
                nhanVienInDb.TENNV = nhanVien.TENNV;
                nhanVienInDb.SDT_NV = nhanVien.SDT_NV;
                nhanVienInDb.DIACHI_NV = nhanVien.DIACHI_NV;
                nhanVienInDb.EMAIL_NV = nhanVien.EMAIL_NV;

                db.SaveChanges();

                return RedirectToAction("AD_QLNV", "Admin");
            }

            ViewBag.MACV = new SelectList(db.CHUCVUs, "MACV", "TENCV", nhanVien.MACV);
            return View(nhanVien);
        }
        public ActionResult Delete_NV(string id)
        {
            if (id == null)
            {
                return RedirectToAction("AD_QLNV", "Admin");
            }

            NHANVIEN nhanVien = db.NHANVIENs.Find(id);

            if (nhanVien == null)
            {
                return RedirectToAction("AD_QLNV", "Admin");
            }

            try
            {
                db.NHANVIENs.Remove(nhanVien);
                db.SaveChanges();
            }
            catch
            {
                return RedirectToAction("AD_QLNV", "Admin");
            }
            return RedirectToAction("AD_QLNV");
        }
        private string LayMaSPTiepTheo()
        {
            var lastSP = db.SANPHAMs.OrderByDescending(x => x.MASP).FirstOrDefault();

            if (lastSP == null)
            {
                return "SP001"; 
            }

            string maCu = lastSP.MASP;
            string phanSo = maCu.Substring(2); 
            int soMoi = 0;

            if (int.TryParse(phanSo, out soMoi))
            {
                soMoi++; 
                return "SP" + soMoi.ToString("D3");
            }

            return "SP" + DateTime.Now.ToString("ddHH");
        }

        [HttpGet]
        public ActionResult NhapHang()
        {
            ViewBag.MaLoai = new SelectList(db.LOAISANPHAMs, "MALOAI", "TENLOAI");
            ViewBag.MaNSX = new SelectList(db.NHASANXUAs, "MANSX", "TENNSX");
            ViewBag.MaNCC = new SelectList(db.NHACUNGCAPs, "MANCC", "TENNCC");

            ViewBag.MaSPSapTao = LayMaSPTiepTheo();

            return View();
        }

        // CÁCH 1: NHẬP THỦ CÔNG
        [HttpPost]
        [ValidateInput(false)]
        public ActionResult XuLyNhapThuCong(SANPHAM sp, MOTA mt, HttpPostedFileBase fileAnh)
        {
            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {
                    string maSP = LayMaSPTiepTheo();
                    string maMT = "MT" + maSP.Substring(2);
                    string maDSA = "IMG" + maSP.Substring(2); 
                    DateTime ngayCN = DateTime.Now;

                    var cnGia = new CAPNHATGIA { NGAYCN = ngayCN, DONGIA_CN = sp.DONGIA_SP };
                    db.CAPNHATGIAs.Add(cnGia);
                    db.SaveChanges();

                    sp.MASP = maSP;
                    sp.NGAYCN = ngayCN;
                    db.SANPHAMs.Add(sp);
                    db.SaveChanges(); 

                    mt.MAMT = maMT;
                    mt.MASP = maSP;
                    db.MOTAs.Add(mt);

                    var dsa = new DANHSACHANH();
                    dsa.MADSA = maDSA;
                    dsa.MASP = maSP;
                    if (fileAnh != null && fileAnh.ContentLength > 0)
                    {
                        string ext = Path.GetExtension(fileAnh.FileName);
                        string _FileName = maSP + ext;
                        string _path = Path.Combine(Server.MapPath("~/Content/HinhAnhPhongVu"), _FileName);
                        fileAnh.SaveAs(_path);
                        dsa.TENANH = _FileName;
                    }
                    else
                    {
                        dsa.TENANH = "default.png";
                    }
                    db.DANHSACHANHs.Add(dsa);

                    db.SaveChanges();
                    transaction.Commit();
                    TempData["Success"] = "Thêm thành công sản phẩm mã: " + maSP;
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    TempData["Error"] = "Lỗi: " + ex.Message;
                }
            }
            return RedirectToAction("NhapHang");
        }

        // CÁCH 2: NHẬP FILE CSV 
        [HttpPost]
        public ActionResult XuLyNhapTuFile(HttpPostedFileBase fileCSV)
        {
            if (fileCSV != null && fileCSV.ContentLength > 0 && fileCSV.FileName.EndsWith(".csv"))
            {
                var loaiDef = db.LOAISANPHAMs.FirstOrDefault();
                var nsxDef = db.NHASANXUAs.FirstOrDefault();
                var nccDef = db.NHACUNGCAPs.FirstOrDefault();

                if (loaiDef == null || nsxDef == null || nccDef == null)
                {
                    TempData["Error"] = "Cần có dữ liệu Loại/NSX/NCC mặc định trước.";
                    return RedirectToAction("NhapHang");
                }

                using (var transaction = db.Database.BeginTransaction())
                {
                    try
                    {
                        int currentMaxNum = 0;
                        var lastSP = db.SANPHAMs.OrderByDescending(x => x.MASP).FirstOrDefault();
                        if (lastSP != null && lastSP.MASP.Length > 2)
                        {
                            int.TryParse(lastSP.MASP.Substring(2), out currentMaxNum);
                        }

                        int countNew = 0;   
                        int countUpdate = 0; 

                        using (StreamReader reader = new StreamReader(fileCSV.InputStream))
                        {
                            string headerLine = reader.ReadLine();

                            while (!reader.EndOfStream)
                            {
                                string line = reader.ReadLine();
                                if (string.IsNullOrWhiteSpace(line)) continue;

                                string[] values = line.Split(',');
                                if (values.Length >= 3)
                                {
                                    string tenSP = values[0].Trim();
                                    decimal giaMoi = decimal.Parse(values[1]);
                                    int soLuongNhap = int.Parse(values[2]);

                                    DateTime ngayCN = DateTime.Now.AddMilliseconds((countNew + countUpdate) * 100);

                                    var spTonTai = db.SANPHAMs.FirstOrDefault(x => x.TENSP.ToLower() == tenSP.ToLower());

                                    if (spTonTai != null)
                                    {

                                        db.CAPNHATGIAs.Add(new CAPNHATGIA { NGAYCN = ngayCN, DONGIA_CN = giaMoi });
                                        db.SaveChanges();

                                        spTonTai.SOLUONGTON = (spTonTai.SOLUONGTON ?? 0) + soLuongNhap;
                                        spTonTai.DONGIA_SP = giaMoi;
                                        spTonTai.NGAYCN = ngayCN; 

                                        db.Entry(spTonTai).State = EntityState.Modified;
                                        db.SaveChanges();

                                        countUpdate++;
                                    }
                                    else
                                    {
                                        currentMaxNum++; 
                                        string maSP = "SP" + currentMaxNum.ToString("D3");
                                        string maMT = "MT" + currentMaxNum.ToString("D3");
                                        string maDSA = "IMG" + currentMaxNum.ToString("D3");

                                        // A. CAPNHATGIA
                                        db.CAPNHATGIAs.Add(new CAPNHATGIA { NGAYCN = ngayCN, DONGIA_CN = giaMoi });
                                        db.SaveChanges();

                                        // B. SANPHAM
                                        var sp = new SANPHAM();
                                        sp.MASP = maSP;
                                        sp.TENSP = tenSP;
                                        sp.DONGIA_SP = giaMoi;
                                        sp.SOLUONGTON = soLuongNhap;
                                        sp.DONVT = (values.Length > 3) ? values[3].Trim() : "Cái";
                                        sp.NGAYCN = ngayCN;
                                        sp.MALOAI = loaiDef.MALOAI;
                                        sp.MANSX = nsxDef.MANSX;
                                        sp.MANCC = nccDef.MANCC;
                                        db.SANPHAMs.Add(sp);
                                        db.SaveChanges();

                                        // C. MOTA
                                        if (values.Length > 4)
                                        {
                                            var mt = new MOTA();
                                            mt.MAMT = maMT;
                                            mt.MASP = maSP;
                                            mt.RAM = values[4].Trim();
                                            mt.CPU = (values.Length > 5) ? values[5].Trim() : "";
                                            mt.ROM = (values.Length > 6) ? values[6].Trim() : "";
                                            mt.MANHINH = (values.Length > 7) ? values[7].Trim() : "";
                                            mt.VGA = (values.Length > 8) ? values[8].Trim() : "";
                                            mt.KHAC = (values.Length > 9) ? values[9].Trim() : "";
                                            db.MOTAs.Add(mt);
                                        }

                                        var dsa = new DANHSACHANH();
                                        dsa.MADSA = maDSA;
                                        dsa.MASP = maSP;
                                        dsa.TENANH = (values.Length > 10) ? values[10].Trim() : "default.png";
                                        db.DANHSACHANHs.Add(dsa);

                                        countNew++;
                                    }
                                }
                            }
                            db.SaveChanges();
                        }
                        transaction.Commit();
                        TempData["Success"] = String.Format("Hoàn tất! Đã thêm mới {0} SP và Cập nhật kho {1} SP.", countNew, countUpdate);
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        TempData["Error"] = "Lỗi xử lý: " + ex.Message;
                    }
                }
            }
            else
            {
                TempData["Error"] = "File không hợp lệ.";
            }

            return RedirectToAction("NhapHang");
        }
        string fileNguon = @"C:\CODE\C#\Do_An_LTWeb\QL_BANMT.bak";

        public ActionResult SaoLuuKhoiPhuc() { return View(); }

        [HttpPost]
        public ActionResult ThucHienSaoLuu()
        {
            try
            {
                db.Database.ExecuteSqlCommand(TransactionalBehavior.DoNotEnsureTransaction,
                    "BACKUP DATABASE QL_BANMT TO DISK = '" + fileNguon + "' WITH FORMAT");
                ViewBag.Msg = "Sao lưu thành công lúc " + DateTime.Now.ToString();
            }
            catch (Exception ex) { ViewBag.Err = "Lỗi: " + ex.Message; }
            return View("SaoLuuKhoiPhuc");
        }

        [HttpPost]
        public ActionResult ThucHienKhoiPhuc()
        {
            try
            {
                string connStr = db.Database.Connection.ConnectionString.Replace("QL_BANMT", "master");

                using (var conn = new System.Data.SqlClient.SqlConnection(connStr))
                {
                    conn.Open();
                    string sql = "ALTER DATABASE QL_BANMT SET SINGLE_USER WITH ROLLBACK IMMEDIATE; " +
                                 "RESTORE DATABASE QL_BANMT FROM DISK = '" + fileNguon + "' WITH REPLACE; " +
                                 "ALTER DATABASE QL_BANMT SET MULTI_USER;";
                    new System.Data.SqlClient.SqlCommand(sql, conn).ExecuteNonQuery();
                }
                ViewBag.Msg = "Khôi phục thành công!";
            }
            catch (Exception ex) { ViewBag.Err = ex.Message; }
            return View("SaoLuuKhoiPhuc");
        }
    }
}