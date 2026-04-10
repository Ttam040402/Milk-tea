namespace Lab03.Models
{
    public class OrderFilterModel
    {
        public string SearchTerm { get; set; }
        public string Status { get; set; }
        public string PaymentStatus { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public string SortBy { get; set; }
    }
}