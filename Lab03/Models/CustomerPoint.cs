using System;
using System.ComponentModel.DataAnnotations;

namespace Lab03.Models
{
    public class CustomerPoint
    {
        public int Id { get; set; }

        // Tham chiếu đến ApplicationUser (khách hàng)
        public string UserId { get; set; }
        public ApplicationUser User { get; set; }

        // Điểm tích lũy
        public int Points { get; set; }

        // Lý do tích lũy điểm (vd: mua hàng, thưởng, v.v.)
        public string Reason { get; set; }

        // Ngày giờ thực hiện
        public DateTime Date { get; set; } = DateTime.UtcNow;
        // Liên kết với OrderHistory (hoặc Order nếu bạn muốn tính điểm từ các đơn hàng cụ thể)
        public int? OrderHistoryId { get; set; }
        public OrderHistory OrderHistory { get; set; }
    }
}
