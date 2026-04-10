using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Lab03.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading.Tasks;
using Lab03.Data;
using System.Security.Claims;
using Lab03.Services;

namespace Lab03.Controllers
{
    //[Authorize(Roles = "Customer")] // Chỉ cho phép người dùng có vai trò Customer truy cập
    public class UserController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ApplicationDbContext _context;
        private readonly OrderService _orderService;
        public UserController(UserManager<ApplicationUser> userManager, ApplicationDbContext context)
        {
            _userManager = userManager;
            _context = context;
        }

        [AllowAnonymous]
        public IActionResult Index(int bestSellerPage = 1)
        {
            int pageSize = 3; // số sản phẩm trên mỗi trang

            // --- XỬ LÝ SẢN PHẨM BÁN CHẠY ---
            var bestSellersQuery = _context.OrderDetails
                .GroupBy(od => od.ProductId)
                .Select(g => new
                {
                    ProductId = g.Key,
                    TotalQuantity = g.Sum(x => x.Quantity)
                })
                .OrderByDescending(g => g.TotalQuantity)
                .Join(_context.Products,
                      g => g.ProductId,
                      p => p.Id,
                      (g, p) => new
                      {
                          p.Id,
                          p.Name,
                          p.Price,
                          p.ImageUrl,
                          p.CategoryId
                      });

            int totalBestSellers = bestSellersQuery.Count();
            int totalBestSellerPages = (int)Math.Ceiling((double)totalBestSellers / pageSize);

            bestSellerPage = Math.Max(1, Math.Min(bestSellerPage, totalBestSellerPages));

            var paginatedBestSellers = bestSellersQuery
                .Skip((bestSellerPage - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            ViewBag.BestSellers = paginatedBestSellers;
            ViewBag.BestSellerCurrentPage = bestSellerPage;
            ViewBag.BestSellerTotalPages = totalBestSellerPages;

            // --- XỬ LÝ DANH MỤC VÀ SẢN PHẨM ---
            var allCategories = _context.Categories
                .Include(c => c.Products)
                .ToList();

            // Filter out categories you don't want to show if not admin
            if (!User.IsInRole("Admin"))
            {
                allCategories = allCategories
                    .Where(c => c.Name != "Dụng cụ" && c.Name != "Vật tư" && c.Name != "Thực phẩm")
                    .ToList();
            }

            // For each category, take only 3 products to display
            var categoriesWithProducts = allCategories.Select(c => new
            {
                Category = c,
                Products = c.Products.Take(3).ToList() // Take first 3 products for preview
            }).ToList();

            ViewBag.CategoriesWithProducts = categoriesWithProducts;

            return View();
        }


        [HttpGet]
        [Authorize]
        public async Task<IActionResult> Profile()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return NotFound();
            }

            var model = new UpdateProfileViewModel
            {
                FullName = user.Fullname,
                Email = user.Email,
                PhoneNumber = user.PhoneNumber,
                GioiTinh = user.GioiTinh,
                NgaySinh = user.NgaySinh
            };

            ViewBag.CurrentPoint = user.Point;

            return View(model);
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Profile(UpdateProfileViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return NotFound();
            }

            // Không đổi username nếu FullName chỉ là tên hiển thị
            user.Fullname = model.FullName;
            user.Email = model.Email;
            user.PhoneNumber = model.PhoneNumber;
            user.GioiTinh = model.GioiTinh;
            user.NgaySinh = model.NgaySinh;

            var result = await _userManager.UpdateAsync(user);
            if (result.Succeeded)
            {
                TempData["SuccessMessage"] = "Cập nhật hồ sơ thành công!";
                return RedirectToAction(nameof(Profile));
            }
            else
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
                return View(model);
            }
        }



        //xem đơn hàng
        // THAY THẾ 2 ACTION NÀY TRONG UserController

        [Authorize]
        public async Task<IActionResult> Orders()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
                return NotFound();

            var orders = await _context.Orders
                .Include(o => o.OrderDetails)
                    .ThenInclude(od => od.Product)
                .Where(o => o.UserId == user.Id)
                .OrderByDescending(o => o.OrderDate)
                .ToListAsync();

            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                return PartialView("_OrdersPartial", orders);
            }

            return View(orders);
        }

        [Authorize]
        public IActionResult OrderDetail(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var order = _context.Orders
                .Include(o => o.User)
                .Include(o => o.OrderDetails)
                    .ThenInclude(od => od.Product)
                .Include(o => o.Discount)
                .FirstOrDefault(o => o.Id == id && o.UserId == userId);

            if (order == null)
                return NotFound();

            return View(order);
        }

        // Thêm action cho User xem đơn hàng của mình
        [Authorize]
        public async Task<IActionResult> MyOrders()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var orders = await _context.Orders
                .Where(o => o.UserId == userId)
                .Select(o => new OrderViewModel
                {
                    Id = o.Id,
                    OrderDate = o.OrderDate,
                    Status = o.Status,
                    TotalBeforeDiscount = o.TotalBeforeDiscount,
                    TotalDiscountAmount = o.TotalDiscountAmount,
                    FinalTotal = o.FinalTotal
                })
                .ToListAsync();

            return View(orders);
        }

        // Action xem chi tiết đơn hàng (cho cả Admin và User)

        

        // Action áp dụng mã giảm giá vào đơn hàng
        [HttpPost]
        public async Task<IActionResult> ApplyDiscount(int orderId, string discountCode)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var order = await _context.Orders.FindAsync(orderId);
            if (order == null || order.UserId != userId)
                return NotFound();

            var result = await _orderService.ApplyDiscountToOrder(orderId, discountCode, userId);

            if (!result)
                TempData["ErrorMessage"] = "Mã giảm giá không hợp lệ hoặc không áp dụng được.";
            else
                TempData["SuccessMessage"] = "Đã áp dụng mã giảm giá thành công.";

            return RedirectToAction(nameof(OrderDetail), new { id = orderId });
        }
        public IActionResult TrackOrder(int id)
        {
            var order = _context.Orders
                .Include(o => o.OrderDetails)
                .ThenInclude(od => od.Product)
                .FirstOrDefault(o => o.Id == id);

            if (order == null)
            {
                return NotFound();
            }

            // Giả sử bạn có View "TrackOrder.cshtml" để hiển thị tiến trình giao hàng
            return View(order);
        }

        public IActionResult About()
        {
            return View();
        }

     

    }
}
