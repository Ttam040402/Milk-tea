using System;
using System.ComponentModel.DataAnnotations;

namespace Lab03.Models
{
    public class Expiration
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string TenSanPham { get; set; }

        [Required]
        [DataType(DataType.Date)]
        public DateTime NgayNhap { get; set; }



        [Required]
        [DataType(DataType.Date)]
        public DateTime NgayHetHan { get; set; }


        [Required(ErrorMessage = "Bạn cần nhập số lượng hủy vào")]
        public int SoLuongHuy { get; set; }

        public string ThucTrang { get; set; }
    }
}
