using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Lab03.Models
{
    public class Equipment
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string TenSanPham { get; set; }

        [Required]
        public int SoLuongHienTai { get; set; }

        [Required]
        public int SoLuongDatMoi { get; set; }
        [Required]
        public int CategoryId { get; set; }

        [ForeignKey("CategoryId")]
        public Category? Category { get; set; }
        public int SoLuongMoi => SoLuongHienTai + SoLuongDatMoi;

      
    }
}
