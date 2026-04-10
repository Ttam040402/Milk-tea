using System;
using System.ComponentModel.DataAnnotations;

namespace Lab03.Models
{
    public class Notification
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string Title { get; set; }

        [Required]
        public string Message { get; set; }

        [Required]
        public string Type { get; set; } // ExpiringProduct, NewContact, NewOrder

        public int RelatedId { get; set; } // ID của sản phẩm/liên hệ/đơn hàng liên quan

        public DateTime CreatedAt { get; set; }

        public bool IsRead { get; set; }
    }
}