using System;
using System.ComponentModel.DataAnnotations;

namespace Lab03.Models
{
    public class NhanVien
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "Tên nhân viên không được để trống")]
        public string Ten { get; set; }

        [Required(ErrorMessage = "Ngày vào làm không được để trống")]
        [DataType(DataType.Date)]
        public DateTime NgayVaoLam { get; set; }

        [Required(ErrorMessage = "Số điện thoại không được để trống")]
        [Phone]
        public string SDT { get; set; }

        [Required(ErrorMessage = "Địa chỉ không được để trống")]
        public string DiaChi { get; set; }

        [Required(ErrorMessage = "Hợp đồng không được để trống")]
        public string HopDong { get; set; }
    }
}
