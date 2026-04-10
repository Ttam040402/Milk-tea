namespace Lab03.Models
{
    public class PendingOrderData
    {
        public string UserId { get; set; }
        public string CustomerFullName { get; set; }
        public string PhoneNumber { get; set; }
        public string Email { get; set; }
        public string ShippingAddress { get; set; }
        public string PaymentMethod { get; set; }
        public string Notes { get; set; }
        public string DiscountCode { get; set; }
        public decimal TotalBeforeDiscount { get; set; }
        public decimal TotalDiscountAmount { get; set; }
        public decimal FinalTotal { get; set; }
        public List<PendingOrderItem> OrderItems { get; set; }
    }

    public class PendingOrderItem
    {
        public int ProductId { get; set; }
        public int Quantity { get; set; }
        public decimal Price { get; set; }
    }
}