

using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Identity;

namespace Lab03.Models
{
    public class Order
    {
        public int Id { get; set; }

        [Required]
        public string UserId { get; set; }

        [Required]
        public DateTime OrderDate { get; set; } = DateTime.Now;

        [Column(TypeName = "decimal(18,2)")]
        [Range(0, double.MaxValue)]
        public decimal TotalPrice { get; set; }

        [Required]
        [StringLength(200)]
        public string ShippingAddress { get; set; }


        [StringLength(500)]
        public string? Notes { get; set; }


        // Navigation properties
        public ApplicationUser User { get; set; }
        public List<OrderDetail> OrderDetails { get; set; } = new List<OrderDetail>();

        [Required]
        [StringLength(50)]
        public string Status { get; set; } = "-";// "Pending", "Processing", "Completed", "Cancelled"

        [StringLength(20)]
        public string PaymentStatus { get; set; } = "Pending"; // "Pending", "Paid", "Cancelled"
        // Computed property
        [NotMapped]
        public string CustomerName => User?.UserName ?? "Unknown";

        // Discount fields
        public string DiscountCode { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal TotalAmount { get; set; }


        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalBeforeDiscount { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalDiscountAmount { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal FinalTotal { get; set; }
        public decimal Total { get; set; } // Cho phép gán giá trị
        // Customer info
        [Required]
        [StringLength(100)]
        public string CustomerFullName { get; set; }

        [Required]
        [Phone]
        public string PhoneNumber { get; set; }

        [Required]
        [EmailAddress]
        public string Email { get; set; }
            
        // Payment
        [Required]
        [StringLength(20)]
        public string PaymentMethod { get; set; } // Nên chuyển thành enum

        // Discount reference
        public int? DiscountId { get; set; }
        public Discount? Discount { get; set; }

    }

    // Nên thêm enum này
    public enum PaymentMethod
    {
        COD,
        Banking,
        Momo,
        CreditCard
    }
}