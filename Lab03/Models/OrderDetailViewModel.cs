using System.ComponentModel.DataAnnotations.Schema;

namespace Lab03.Models
{
    public class OrderDetailViewModel
    {
        public int Id { get; set; }
        public string UserName { get; set; }
        public string PhoneNumber { get; set; }
        public string Email { get; set; }
        public DateTime OrderDate { get; set; }
        public string Status { get; set; }
        public string ShippingAddress { get; set; }
        public string PaymentMethod { get; set; }

        // Discount information
        public string DiscountCode { get; set; }
        public string DiscountDescription { get; set; }
        public decimal DiscountValue { get; set; }

        // Price information
        public decimal TotalBeforeDiscount { get; set; }
        public decimal TotalDiscountAmount { get; set; }
        public decimal FinalTotal { get; set; }

        // Order items
        public List<OrderItemViewModel> OrderItems { get; set; }

        // Additional calculated properties
        [NotMapped]
        public bool HasDiscount => !string.IsNullOrEmpty(DiscountCode);
    }
}