namespace Lab03.Models
{
    public class DiscountViewModel
    {
        public string Code { get; set; }
        public string Name { get; set; }
        public DiscountType Type { get; set; }
        public decimal Value { get; set; }
        public decimal MaximumDiscountAmount { get; set; }
        public string Description { get; set; }
    }
}
