using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Web;

namespace _08_WebsiteMuaBanMayTinh.Models
{
    public class MySecurity
    {
        /// <summary>
        /// Hàm băm mật khẩu bằng thuật toán MD5 (Dùng cho database cũ)
        /// </summary>
        public static string HashMD5(string text)
        {
            // Chuyển chuỗi thành mảng byte dùng UTF8
            using (var md5 = MD5.Create())
            {
                byte[] inputBytes = Encoding.UTF8.GetBytes(text);
                byte[] hashBytes = md5.ComputeHash(inputBytes);

                // Chuyển mảng byte (đã băm) thành chuỗi Hexadecimal
                StringBuilder sb = new StringBuilder();
                for (int i = 0; i < hashBytes.Length; i++)
                {
                    // "X2" đảm bảo mỗi byte được biểu diễn bằng 2 ký tự hex
                    sb.Append(hashBytes[i].ToString("X2"));
                }
                return sb.ToString();
            }
        }
    }
}