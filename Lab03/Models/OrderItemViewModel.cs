namespace Lab03.Models
{
    public class OrderItemViewModel
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; }
        public decimal Price { get; set; }
        public int Quantity { get; set; }
        public string DiscountName { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal PriceAfterDiscount { get; set; }

        //mo
        public decimal Total { get; set; } // Cho phép gán giá trị
        //public decimal Total => Price * Quantity;
        public decimal FinalPrice => Price - DiscountAmount;
        public decimal FinalTotal => FinalPrice * Quantity;
    }

}
