using System;
using System.ComponentModel.DataAnnotations.Schema;
using Lab03.Models;

namespace Lab03.Models
{
    public class UserDiscount
    {
        public int Id { get; set; }
        public string UserId { get; set; }
        public int DiscountId { get; set; }
        public bool IsUsed { get; set; }
        public DateTime SavedDate { get; set; }
        public DateTime? UsedDate { get; set; }

        // Thêm trường OrderId để theo dõi áp dụng vào đơn hàng nào
        [ForeignKey("Order")]
        public int? OrderId { get; set; }  // Cho phép null khi mã mới được lưu nhưng chưa dùng
        // Navigation properties
        public virtual ApplicationUser User { get; set; }
        public virtual Discount Discount { get; set; }
    }
}