using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using _08_WebsiteMuaBanMayTinh.Models;

namespace _08_WebsiteMuaBanMayTinh.Controllers
{
    
    public class HomeController : Controller
    {
        QL_BANMTEntities db = new QL_BANMTEntities();

        public ActionResult GioiThieu()
        {
            return View();
        }
        public ActionResult TrangChu()
        {
            var dssp = db.SANPHAMs.Take(12).Where(s=>s.SOLUONGTON>0).ToList();
            return View(dssp);
        }

        public ActionResult ChiTietSanPham(string id)
        {
            var sp = db.SANPHAMs.SingleOrDefault(s => s.MASP == id);
            if (sp == null)
            {
                return HttpNotFound();
            }
            ViewBag.SPcungNSX = db.SANPHAMs.Where(s=>s.MANSX == sp.MANSX).ToList();
            ViewBag.SPcungLSP = db.SANPHAMs.Where(s => s.MALOAI == sp.MALOAI).ToList();

            return View(sp);
        }

        [HttpPost]
        public ActionResult XLTK(string txtTuKhoa)
        {
            var dssp = db.SANPHAMs
                               .Where(t => t.TENSP.Contains(txtTuKhoa) && t.SOLUONGTON>=0)
                               .ToList();
            return View("TrangChu", dssp);
        }

        public ActionResult Menu2Cap()
        {
            return PartialView();
        }
        public ActionResult MenuNSX()
        {
            List<NHASANXUA> dsnsx = db.NHASANXUAs.Take(5).ToList();
            return PartialView(dsnsx);
        }
        public ActionResult HTtheoNSX(string id)
        {
            var dssp = db.SANPHAMs.Where(t => t.MANSX == id && t.SOLUONGTON >= 0).ToList();
            return View("TrangChu", dssp);
        }
        public ActionResult MenuLSP()
        {
            List<LOAISANPHAM> dslsp = db.LOAISANPHAMs.Take(5).ToList();
            return PartialView(dslsp);
        }
        public ActionResult HTtheoLSP(string id)
        {
            var dssp = db.SANPHAMs.Where(t => t.MALOAI == id && t.SOLUONGTON >= 0).ToList();
            return View("TrangChu", dssp);
        }


        public ActionResult LogOut()
        {
            Session["AccountType"] = null;
            Session["UserID"] = null;
            Session["UserEmail"] = null;
            Session["GioHang"] = null;
            return RedirectToAction("TrangChu");
        }
    }
}