using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;

namespace Lab03.Models
{
    public class OrderHistory
    {
        public int Id { get; set; }

        [Required]
        public int OrderId { get; set; }

        [ForeignKey("OrderId")]
        public Order Order { get; set; }

        [Required]
        [StringLength(450)]
        public string ChangedBy { get; set; }

        [Required]
        public DateTime ChangeDate { get; set; }

        [Required]
        [StringLength(50)]
        public string ChangeType { get; set; } // "StatusChange", "DiscountApplied", "NoteAdded", etc.

        public string OldValue { get; set; }
        public string NewValue { get; set; }

        public string Notes { get; set; }
        // Liên kết với CustomerPoint (Điểm tích lũy cho từng đơn hàng)
        public ICollection<CustomerPoint> CustomerPoints { get; set; }
    }
}
