namespace Lab03.Models
{
    public class AdminOrderDetailViewModel
    {
        public int Id { get; set; }

        // Thông tin khách hàng
        public string CustomerFullName { get; set; }
        public string Email { get; set; }
        public string PhoneNumber { get; set; }
        public string ShippingAddress { get; set; }

        // Thông tin người dùng (nếu có)
        public ApplicationUser? User { get; set; }

        // Thông tin đơn hàng
        public string Status { get; set; }
        public string PaymentMethod { get; set; }
        public string PaymentStatus { get; set; }
        public DateTime OrderDate { get; set; }

        // Giảm giá
        public Discount? Discount { get; set; }
        public decimal TotalBeforeDiscount { get; set; }
        public decimal TotalDiscountAmount { get; set; }
        public decimal FinalTotal { get; set; }

        // Danh sách sản phẩm
        public List<OrderDetail> OrderDetails { get; set; } = new List<OrderDetail>();
        public Order Order { get; set; }
        public List<string> AvailableStatuses { get; set; }
        public List<OrderItemViewModel> OrderItems { get; set; }
        public List<OrderHistory> History { get; set; }
    }
}
