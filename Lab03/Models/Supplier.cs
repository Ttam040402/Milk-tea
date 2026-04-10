
using System.ComponentModel.DataAnnotations;

namespace Lab03.Models // Đúng namespace
{
    public class Supplier
    {
        public int Id { get; set; }

        [Required]
        [Display(Name = "Tên nhà cung cấp")]
        public string Name { get; set; }

        [Required]
        [Display(Name = "Địa chỉ")]
        public string Address { get; set; }

        [Required]
        [Display(Name = "Số điện thoại")]
        [Phone]
        public string Phone { get; set; }

        [Required]
        [Display(Name = "Ngày đặt")]
        public DateTime OrderDate { get; set; }

        [Required]
        [Display(Name = "Ngày giao")]
        public DateTime DeliveryDate { get; set; }
    }
}
