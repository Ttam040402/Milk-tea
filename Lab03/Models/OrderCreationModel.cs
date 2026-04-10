using System.Collections.Generic;

namespace Lab03.Models
{
    
    public class OrderCreationModel
    {
        public decimal TotalPrice { get; set; }
        public string ShippingAddress { get; set; }

        public string CustomerFullName { get; set; }
        public string PhoneNumber { get; set; }
        public string Email { get; set; }
        public string PaymentMethod { get; set; }

        public List<OrderItemModel> Items { get; set; }
        public int? DiscountId { get; set; }
        public decimal DiscountAmount { get; set; }
    }

    public class OrderItemModel
    {
        public int ProductId { get; set; }
        public int Quantity { get; set; }
        public decimal Price { get; set; }

        // 🔥 Phần này là để xử lý giảm giá
        public int? DiscountId { get; set; }
        public decimal DiscountAmount { get; set; }
    }

}