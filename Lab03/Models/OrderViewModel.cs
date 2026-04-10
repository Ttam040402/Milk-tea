namespace Lab03.Models
{
    public class OrderViewModel
    {
        public int Id { get; set; }
        public string UserName { get; set; }
        public string PhoneNumber { get; set; }
        public DateTime OrderDate { get; set; }
        public string Status { get; set; }

        // Thông tin giảm giá
        public DiscountViewModel Discount { get; set; }

        // Thông tin tiền
        public decimal TotalBeforeDiscount { get; set; }
        public decimal TotalDiscountAmount { get; set; }
        public decimal FinalTotal { get; set; }

        // Danh sách sản phẩm
        public List<OrderItemViewModel> OrderItems { get; set; }


   

       
    }
}
