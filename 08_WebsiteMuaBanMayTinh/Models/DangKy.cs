using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Web;
using _08_WebsiteMuaBanMayTinh.Models;

namespace _08_WebsiteMuaBanMayTinh.Models
{
    public class DangKy
    {
        QL_BANMTEntities db= new QL_BANMTEntities();
        [Required(ErrorMessage = "Vui lòng nhập Email.")]
        [EmailAddress(ErrorMessage = "Email không đúng định dạng.")]
        [Display(Name = "Email")] 
        public string Email { get; set; }


        [Required(ErrorMessage = "Vui lòng nhập Mật khẩu.")]
       
        [StringLength(100, ErrorMessage = "{0} phải dài ít nhất {2} ký tự.", MinimumLength = 6)]
        [DataType(DataType.Password)] 
        [Display(Name = "Mật khẩu")]
        public string Password { get; set; }


        [Required(ErrorMessage = "Vui lòng nhập lại Mật khẩu.")]
        [DataType(DataType.Password)]
        [Display(Name = "Xác nhận Mật khẩu")]
        [Compare("Password", ErrorMessage = "Mật khẩu và xác nhận mật khẩu không khớp.")]
        public string ConfirmPassword { get; set; }
       
    }
}