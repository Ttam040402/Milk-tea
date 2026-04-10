using Lab03.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading.Tasks;
using Lab03.Data;
using System.Security.Claims;

namespace Lab03.Controllers
{
    [Authorize]
    public class DiscountController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public DiscountController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // Hiển thị danh sách ưu đãi có sẵn
        [AllowAnonymous]
        public async Task<IActionResult> Index()
        {
            var currentUserId = _userManager.GetUserId(User);

            // Lọc các mã KHÔNG bị ẩn
            var availableDiscounts = await _context.Discounts
                .Where(d => !d.IsHidden &&
                            d.IsActive &&
                            d.StartDate <= DateTime.Now &&
                            d.EndDate >= DateTime.Now)
                .ToListAsync();

            // Log để kiểm tra
            Console.WriteLine($"Tổng số ưu đãi hiển thị cho user: {availableDiscounts.Count}");

            // Lấy danh sách ưu đãi đã lưu
            var savedDiscountIds = await _context.UserDiscounts
                .Where(ud => ud.UserId == currentUserId && !ud.IsUsed)
                .Select(ud => ud.DiscountId)
                .ToListAsync();

            ViewBag.SavedDiscounts = savedDiscountIds;

            return View(availableDiscounts);
        }

        // Lưu ưu đãi vào tài khoản
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveDiscount(int discountId)
        {
            var currentUserId = _userManager.GetUserId(User);

            // Kiểm tra xem người dùng đã lưu ưu đãi này chưa
            var existingSave = await _context.UserDiscounts
                .FirstOrDefaultAsync(ud => ud.UserId == currentUserId && ud.DiscountId == discountId && !ud.IsUsed);

            if (existingSave == null)
            {
                var userDiscount = new UserDiscount
                {
                    UserId = currentUserId,
                    DiscountId = discountId,
                    IsUsed = false,
                    SavedDate = DateTime.Now
                };

                _context.Add(userDiscount);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index));
        }

        // Hiển thị danh sách ưu đãi đã lưu
        public async Task<IActionResult> MySavedDiscounts()
        {
            var currentUserId = _userManager.GetUserId(User);

            var savedDiscounts = await _context.UserDiscounts
                .Include(ud => ud.Discount)
                .Where(ud => ud.UserId == currentUserId && !ud.IsUsed)
                .ToListAsync();

            return View(savedDiscounts);
        }
        [AllowAnonymous]
        [HttpGet]
        public async Task<IActionResult> CheckDiscount(string code)
        {
            var discount = await _context.Discounts
                .FirstOrDefaultAsync(d => d.Code == code &&
                                        d.IsActive &&
                                        !d.IsHidden &&  // Lọc mã đã ẩn
                                        d.StartDate <= DateTime.Now &&
                                        d.EndDate >= DateTime.Now &&
                                        (d.UsageLimit == 0 || d.UsageCount < d.UsageLimit));

            if (discount == null)
            {
                return Json(new { success = false, message = "Mã giảm giá không hợp lệ hoặc đã hết hạn" });
            }

            return Json(new
            {
                success = true,
                discount = new
                {
                    id = discount.Id,
                    code = discount.Code,
                    type = discount.Type.ToString(),
                    value = discount.Value,
                    maxAmount = discount.MaximumDiscountAmount,
                    minOrder = discount.MinimumOrderValue
                }
            });
        }

        public async Task<IActionResult> RemoveSavedDiscount(int userDiscountId)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var userDiscount = await _context.UserDiscounts
                .FirstOrDefaultAsync(ud => ud.Id == userDiscountId && ud.UserId == userId);

            if (userDiscount != null)
            {
                _context.UserDiscounts.Remove(userDiscount);
                await _context.SaveChangesAsync();

                TempData["Message"] = "Đã xóa ưu đãi khỏi danh sách";
            }
            else
            {
                TempData["Error"] = "Không tìm thấy ưu đãi";
            }

            return RedirectToAction(nameof(MySavedDiscounts));
        }
    }
}