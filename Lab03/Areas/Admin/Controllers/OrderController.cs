using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Lab03.Models;
using System.Linq;
using Lab03.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Lab03.Services;

namespace Lab03.Controllers
{
    [Authorize(Roles = "User")]
    public class OrderController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ApplicationDbContext _context;
        private readonly ILogger<OrderController> _logger;
        private readonly DiscountService _discountService;

        public OrderController(
            UserManager<ApplicationUser> userManager,
            ApplicationDbContext context,
            ILogger<OrderController> logger,
            DiscountService discountService)
        {
            _userManager = userManager;
            _context = context;
            _logger = logger;
            _discountService = discountService;
        }

        public async Task<IActionResult> Index()
        {
            var userId = _userManager.GetUserId(User);
            var orders = await _context.Orders
                .Where(o => o.UserId == userId)
                .Include(o => o.OrderDetails)
                .ThenInclude(od => od.Product)
                .Include(o => o.Discount)
                .OrderByDescending(o => o.OrderDate)
                .ToListAsync();

            return View(orders);
        }

        [HttpPost]
        [Authorize]
        public async Task<IActionResult> CreateOrder([FromBody] OrderCreationModel model)
        {
            try
            {
                var user = await _userManager.GetUserAsync(User);
                if (user == null) return Unauthorized();

                // Validate model
                if (model.Items == null || !model.Items.Any())
                {
                    return BadRequest("Đơn hàng phải có ít nhất một sản phẩm");
                }

                // Calculate totals
                decimal totalBeforeDiscount = model.Items.Sum(item => item.Price * item.Quantity);
                decimal discountAmount = 0m; // Khởi tạo với 0m thay vì 0
                Discount discount = null;

                // Process discount if applied
                if (model.DiscountId.HasValue)
                {
                    discount = await _context.Discounts.FindAsync(model.DiscountId.Value);

                    if (discount != null)
                    {
                        // Validate discount
                        if (!ValidateDiscount(discount, totalBeforeDiscount, out string validationError))
                        {
                            return BadRequest(validationError);
                        }

                        // Calculate discount amount
                        discountAmount = CalculateDiscountAmount(discount, totalBeforeDiscount);

                        // Update discount usage
                        discount.UsageCount++;
                        _context.Update(discount);
                    }
                }

                // Create order details
                var orderDetails = model.Items.Select(item => new OrderDetail
                {
                    ProductId = item.ProductId,
                    Quantity = item.Quantity,
                    Price = item.Price,
                    DiscountId = item.DiscountId,
                    DiscountAmount = item.DiscountAmount,
                    PriceAfterDiscount = item.Price - (item.DiscountAmount) // Đã sửa
                }).ToList();

                // Create order
                var order = new Order
                {
                    UserId = user.Id,
                    OrderDate = DateTime.Now,
                    ShippingAddress = model.ShippingAddress,
                    Status = "Pending",
                    CustomerFullName = model.CustomerFullName,
                    PhoneNumber = model.PhoneNumber,
                    Email = model.Email,
                    PaymentMethod = model.PaymentMethod,
                    TotalBeforeDiscount = totalBeforeDiscount,
                    TotalDiscountAmount = discountAmount,
                    FinalTotal = totalBeforeDiscount - discountAmount,
                    DiscountId = model.DiscountId,
                    OrderDetails = orderDetails
                };

                _context.Orders.Add(order);
                await _context.SaveChangesAsync();

                _logger.LogInformation($"Created new order #{order.Id} for user {user.Id}");

                return Ok(new
                {
                    success = true,
                    orderId = order.Id,
                    total = order.FinalTotal
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating order");
                return StatusCode(500, "Có lỗi xảy ra khi tạo đơn hàng");
            }
        }

        public async Task<IActionResult> Detail(int id)
        {
            var userId = _userManager.GetUserId(User);
            var order = await _context.Orders
                .Include(o => o.User)
                .Include(o => o.OrderDetails)
                .ThenInclude(od => od.Product)
                .Include(o => o.Discount)
                .FirstOrDefaultAsync(o => o.Id == id && o.UserId == userId);

            if (order == null)
            {
                return NotFound();
            }

            var viewModel = new OrderDetailViewModel
            {
                Id = order.Id,
                UserName = order.User.UserName,
                PhoneNumber = order.PhoneNumber,
                Email = order.Email,
                OrderDate = order.OrderDate,
                Status = order.Status,
                ShippingAddress = order.ShippingAddress,
                PaymentMethod = order.PaymentMethod,
                TotalBeforeDiscount = order.TotalBeforeDiscount,
                TotalDiscountAmount = order.TotalDiscountAmount,
                FinalTotal = order.FinalTotal,
                DiscountCode = order.Discount?.Code,
                DiscountDescription = order.Discount?.Description,
                DiscountValue = order.TotalDiscountAmount,
                OrderItems = order.OrderDetails.Select(od => new OrderItemViewModel
                {
                    ProductId = od.ProductId,
                    ProductName = od.Product.Name,
                    Price = od.Price,
                    Quantity = od.Quantity,
                    DiscountAmount = od.DiscountAmount ?? 0m, // Sửa thành 0m
                    PriceAfterDiscount = od.PriceAfterDiscount,
                    Total = od.Price * od.Quantity - (od.DiscountAmount ?? 0m) // Sửa thành 0m
                }).ToList()
            };

            return View(viewModel);
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> UpdateStatus(int id, string status)
        {
            var order = await _context.Orders.FindAsync(id);
            if (order == null)
            {
                return NotFound();
            }

            order.Status = status;
            await _context.SaveChangesAsync();

            TempData["Message"] = $"Đã cập nhật trạng thái đơn hàng #{id} thành {status}";
            return RedirectToAction("Detail", new { id });
        }
        [HttpPost]
        public async Task<IActionResult> ApplyDiscount(string discountCode, decimal totalAmount)
        {
            var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

            var result = await _discountService.ApplyDiscountToOrder(discountCode, totalAmount, userId);

            if (result.success)
            {
                ViewBag.DiscountAmount = result.discountAmount;
                ViewBag.Message = result.message;
                // Có thể lưu vào session hoặc truyền lại view tùy bạn
            }
            else
            {
                ViewBag.Error = result.message;
            }

            return View(); // hoặc return RedirectToAction(...) tùy luồng của bạn
        }
        #region Helper Methods

        private bool ValidateDiscount(Discount discount, decimal orderTotal, out string errorMessage)
        {
            errorMessage = null;

            if (DateTime.Now < discount.StartDate || DateTime.Now > discount.EndDate)
            {
                errorMessage = "Mã giảm giá không còn hiệu lực";
                return false;
            }

            if (!discount.IsActive)
            {
                errorMessage = "Mã giảm giá không khả dụng";
                return false;
            }

            if (discount.UsageLimit > 0 && discount.UsageCount >= discount.UsageLimit)
            {
                errorMessage = "Mã giảm giá đã hết lượt sử dụng";
                return false;
            }

            if (orderTotal < discount.MinimumOrderValue)
            {
                errorMessage = $"Đơn hàng tối thiểu {discount.MinimumOrderValue.ToString("N0")} VNĐ để áp dụng mã này";
                return false;
            }

            return true;
        }

        private decimal CalculateDiscountAmount(Discount discount, decimal orderTotal)
        {
            if (discount.Type == DiscountType.Percentage)
            {
                var amount = orderTotal * discount.Value / 100m; // Thêm 'm' cho giá trị phần trăm

                if (discount.MaximumDiscountAmount > 0 &&
                    amount > discount.MaximumDiscountAmount)
                {
                    return discount.MaximumDiscountAmount;
                }

                return amount;
            }

            // Fixed amount discount
            return discount.Value;
        }

        #endregion
    }
}