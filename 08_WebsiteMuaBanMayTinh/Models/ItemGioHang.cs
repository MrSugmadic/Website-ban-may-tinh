using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace _08_WebsiteMuaBanMayTinh.Models
{
    public class ItemGioHang
    {
        private QL_BANMTEntities db = new QL_BANMTEntities();

        public string iMaSP { get; set; }
        public string sTenSP { get; set; }
        public string sAnhBia { get; set; }
        public double dDonGia { get; set; }
        public int iSoLuong { get; set; }

        public double dThanhTien
        {
            get { return iSoLuong * dDonGia; }
        }

        public ItemGioHang(string MaSP)
        {
            iMaSP = MaSP;
            SANPHAM sp = db.SANPHAMs.SingleOrDefault(n => n.MASP == iMaSP);
            if (sp != null)
            {
                sTenSP = sp.TENSP;
                var anh = sp.DANHSACHANHs.FirstOrDefault();
                sAnhBia = (anh != null) ? anh.TENANH : "no-image.jpg";
                dDonGia = double.Parse(sp.DONGIA_SP.ToString());
                iSoLuong = 1;
            }
        }
    }
}