using System.ComponentModel.DataAnnotations;

namespace Lab03.Models
{
    public class ShippingAddress
    {
        public int Id { get; set; }

        [Required]
        public string UserId { get; set; }

        [Required]
        [StringLength(100)]
        public string ReceiverName { get; set; }

        [Required]
        [Phone]
        [StringLength(20)]
        public string ReceiverPhone { get; set; }

        [Required]
        [StringLength(500)]
        public string FullAddress { get; set; }

        public bool IsDefault { get; set; } = false;

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // Navigation
        public virtual ApplicationUser User { get; set; }
    }
}