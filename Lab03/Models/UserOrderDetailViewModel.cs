namespace Lab03.Models
{
    public class UserOrderDetailViewModel
    {
        public int Id { get; set; }
        public DateTime OrderDate { get; set; }
        public string Status { get; set; }
        public decimal TotalBeforeDiscount { get; set; }
        public decimal TotalDiscountAmount { get; set; }
        public decimal FinalTotal { get; set; }
        public List<UserOrderItemViewModel> OrderItems { get; set; }
    }
}
