using Lab03.Data;
using Lab03.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading.Tasks;
using System.Security.Claims;
namespace Lab03.Services
{
    // Service để áp dụng ưu đãi vào đơn hàng (Services/DiscountService.cs)
    public class DiscountService
    {
        private readonly ApplicationDbContext _context;

        public DiscountService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<(bool success, string message, decimal discountAmount)> ApplyDiscountToOrder(string code, decimal orderTotal, string userId)
        {
            // Tìm ưu đãi theo mã
            var discount = await _context.Discounts
                .FirstOrDefaultAsync(d => d.Code == code && d.IsActive);

            if (discount == null)
            {
                return (false, "Mã ưu đãi không tồn tại hoặc đã hết hạn", 0);
            }

            var currentDate = DateTime.Now;
            if (currentDate < discount.StartDate || currentDate > discount.EndDate)
            {
                return (false, "Mã ưu đãi không trong thời gian khuyến mãi", 0);
            }

            if (discount.UsageLimit > 0 && discount.UsageCount >= discount.UsageLimit)
            {
                return (false, "Mã ưu đãi đã hết lượt sử dụng", 0);
            }

            if (orderTotal < discount.MinimumOrderValue)
            {
                return (false, $"Đơn hàng cần tối thiểu {discount.MinimumOrderValue:N0} để áp dụng mã này", 0);
            }

            // Tính số tiền giảm giá
            decimal discountAmount = 0;
            if (discount.Type == DiscountType.Percentage)
            {
                discountAmount = orderTotal * (discount.Value / 100);
            }
            else // FixedAmount
            {
                discountAmount = discount.Value;
            }

            // Áp dụng giới hạn giảm giá tối đa nếu có
            if (discount.MaximumDiscountAmount > 0 && discountAmount > discount.MaximumDiscountAmount)
            {
                discountAmount = discount.MaximumDiscountAmount;
            }

            // Cập nhật lượt sử dụng của mã
            discount.UsageCount++;

            // Cập nhật trạng thái sử dụng cho người dùng nếu đã lưu mã
            if (!string.IsNullOrEmpty(userId))
            {
                var userDiscount = await _context.UserDiscounts
                    .FirstOrDefaultAsync(ud => ud.UserId == userId && ud.DiscountId == discount.Id && !ud.IsUsed);

                if (userDiscount != null)
                {
                    userDiscount.IsUsed = true;
                    userDiscount.UsedDate = DateTime.Now;
                }
            }

            await _context.SaveChangesAsync();

            return (true, "Áp dụng mã giảm giá thành công", discountAmount);
        }
    }
}

