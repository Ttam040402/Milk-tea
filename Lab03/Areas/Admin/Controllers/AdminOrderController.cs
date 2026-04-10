using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Lab03.Models;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading.Tasks;
using Lab03.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using jsreport.Types;
using jsreport.AspNetCore;
using Rotativa.AspNetCore;

namespace Lab03.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class AdminOrderController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<AdminOrderController> _logger;
        private readonly UserManager<ApplicationUser> _userManager;

        public AdminOrderController(
            ApplicationDbContext context,
            ILogger<AdminOrderController> logger,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _logger = logger;
            _userManager = userManager;
        }

        public IActionResult Index(OrderFilterModel filter)
        {
            var orders = _context.Orders
                .Include(o => o.User)
                .AsQueryable();

            // Lọc theo tìm kiếm
            if (!string.IsNullOrEmpty(filter.SearchTerm))
            {
                orders = orders.Where(o =>
                    o.Id.ToString().Contains(filter.SearchTerm) ||
                    o.CustomerFullName.Contains(filter.SearchTerm) ||
                    (o.User != null && o.User.UserName.Contains(filter.SearchTerm)) ||
                    (o.User != null && o.User.PhoneNumber.Contains(filter.SearchTerm))
                );
            }

            // Lọc theo trạng thái đơn hàng
            if (!string.IsNullOrEmpty(filter.Status))
            {
                orders = orders.Where(o => o.Status == filter.Status);
            }

            // Lọc theo trạng thái thanh toán
            if (!string.IsNullOrEmpty(filter.PaymentStatus))
            {
                orders = orders.Where(o => o.PaymentStatus == filter.PaymentStatus);
            }

            // Lọc theo ngày bắt đầu
            if (filter.StartDate != null)
            {
                orders = orders.Where(o => o.OrderDate >= filter.StartDate);
            }

            // Lọc theo ngày kết thúc
            if (filter.EndDate != null)
            {
                orders = orders.Where(o => o.OrderDate <= filter.EndDate);
            }

            // Sắp xếp
            if (!string.IsNullOrEmpty(filter.SortBy))
            {
                switch (filter.SortBy)
                {
                    case "date_desc":
                        orders = orders.OrderByDescending(o => o.OrderDate);
                        break;
                    case "date_asc":
                        orders = orders.OrderBy(o => o.OrderDate);
                        break;
                    case "total_asc":
                        orders = orders.OrderBy(o => o.FinalTotal);
                        break;
                    case "total_desc":
                        orders = orders.OrderByDescending(o => o.FinalTotal);
                        break;
                    default:
                        orders = orders.OrderByDescending(o => o.OrderDate);
                        break;
                }
            }
            else
            {
                //// Mặc định: Đơn chờ thanh toán lên đầu, sau đó mới nhất
                //orders = orders
                //    .OrderByDescending(o => o.PaymentStatus == "Pending" &&
                //                           (o.PaymentMethod == "banking" || o.PaymentMethod == "momo"))
                //    .ThenByDescending(o => o.OrderDate);
                // Mặc định: đơn mới nhất lên đầu
                orders = orders.OrderByDescending(o => o.OrderDate);
            }

            var filteredOrders = orders.ToList();
            ViewBag.CurrentFilter = filter;

            CheckNewOrders();

            return View(filteredOrders);
        }

        private async Task CheckNewOrders()
        {
            var lastChecked = HttpContext.Session.GetString("LastOrderCheck") ?? DateTime.MinValue.ToString();
            var lastCheckedDate = DateTime.Parse(lastChecked);

            var newOrders = await _context.Orders
                .Where(o => o.OrderDate > lastCheckedDate)
                .ToListAsync();

            foreach (var order in newOrders)
            {
                var notification = new Notification
                {
                    Title = "Đơn hàng mới",
                    Message = $"Đơn hàng #{order.Id} từ {order.CustomerFullName}",
                    Type = "NewOrder",
                    RelatedId = order.Id,
                    CreatedAt = DateTime.Now,
                    IsRead = false
                };

                _context.Notifications.Add(notification);
            }

            await _context.SaveChangesAsync();
            HttpContext.Session.SetString("LastOrderCheck", DateTime.Now.ToString());
        }

        public async Task<IActionResult> Details(int id)
        {
            var order = await _context.Orders
                .Include(o => o.User)
                .Include(o => o.OrderDetails)
                    .ThenInclude(od => od.Product)
                .Include(o => o.OrderDetails)
                    .ThenInclude(od => od.Discount)
                .Include(o => o.Discount)
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null)
            {
                return NotFound();
            }

            var vm = new AdminOrderDetailViewModel
            {
                Id = order.Id,
                CustomerFullName = order.CustomerFullName,
                Email = order.Email,
                PhoneNumber = order.PhoneNumber,
                ShippingAddress = order.ShippingAddress,
                Status = order.Status,
                PaymentMethod = order.PaymentMethod,
                PaymentStatus = order.PaymentStatus,
                OrderDate = order.OrderDate,
                Discount = order.Discount,
                TotalBeforeDiscount = order.TotalBeforeDiscount,
                TotalDiscountAmount = order.TotalDiscountAmount,
                FinalTotal = order.FinalTotal,
                OrderDetails = order.OrderDetails.ToList(),
                User = order.User
            };

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(int id, string status, string paymentStatus)
        {
            var order = await _context.Orders.FindAsync(id);
            if (order == null)
            {
                return NotFound();
            }

            // Ghi log thay đổi
            var oldStatus = order.Status;
            var oldPaymentStatus = order.PaymentStatus;

            order.Status = status;
            order.PaymentStatus = paymentStatus;

            order.Notes = $"[{DateTime.Now:dd/MM/yyyy HH:mm}] Admin {User.Identity.Name}: Cập nhật trạng thái từ '{oldStatus}' thành '{status}', thanh toán từ '{oldPaymentStatus}' thành '{paymentStatus}'\n{order.Notes}";

            await _context.SaveChangesAsync();

            _logger.LogInformation($"Admin {User.Identity.Name} updated order #{id} - Status: {oldStatus} -> {status}, Payment: {oldPaymentStatus} -> {paymentStatus}");

            TempData["SuccessMessage"] = $"Đã cập nhật đơn hàng #{id} thành công";
            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost]
        public async Task<IActionResult> ApplyDiscount(int orderId, string discountCode)
        {
            try
            {
                var order = await _context.Orders
                    .Include(o => o.OrderDetails)
                    .Include(o => o.Discount)
                    .FirstOrDefaultAsync(o => o.Id == orderId);

                if (order == null)
                {
                    return NotFound();
                }

                var discount = await _context.Discounts
                    .FirstOrDefaultAsync(d => d.Code == discountCode && d.IsActive);

                if (discount == null)
                {
                    TempData["ErrorMessage"] = "Mã giảm giá không hợp lệ hoặc không khả dụng";
                    return RedirectToAction(nameof(Details), new { id = orderId });
                }

                if (!ValidateDiscount(discount, order.TotalBeforeDiscount, out string errorMessage))
                {
                    TempData["ErrorMessage"] = errorMessage;
                    return RedirectToAction(nameof(Details), new { id = orderId });
                }

                decimal discountAmount = CalculateDiscountAmount(discount, order.TotalBeforeDiscount);

                // Tạo lịch sử thay đổi
                var changeLog = new OrderHistory
                {
                    OrderId = order.Id,
                    ChangedBy = User.Identity.Name,
                    ChangeType = "DiscountApplied",
                    OldValue = order.DiscountId?.ToString(),
                    NewValue = discount.Id.ToString(),
                    ChangeDate = DateTime.Now,
                    Notes = $"Áp dụng mã giảm giá {discount.Code}"
                };

                // Cập nhật đơn hàng
                order.DiscountId = discount.Id;
                order.TotalDiscountAmount = discountAmount;
                order.FinalTotal = order.TotalBeforeDiscount - discountAmount;

                // Cập nhật số lần sử dụng discount
                discount.UsageCount++;

                _context.OrderHistories.Add(changeLog);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = $"Đã áp dụng mã giảm giá {discount.Code} thành công. Giảm: {discountAmount.ToString("N0")} VNĐ";
                return RedirectToAction(nameof(Details), new { id = orderId });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error applying discount to order {orderId}");
                TempData["ErrorMessage"] = "Có lỗi xảy ra khi áp dụng mã giảm giá: " + ex.Message;
                return RedirectToAction(nameof(Details), new { id = orderId });
            }
        }

        [HttpPost]
        public async Task<IActionResult> AddNote(int orderId, string note)
        {
            var order = await _context.Orders.FindAsync(orderId);
            if (order == null)
            {
                return NotFound();
            }

            order.Notes = $"[{DateTime.Now}] {User.Identity.Name}: {note}\n{order.Notes}";
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Đã thêm ghi chú vào đơn hàng";
            return RedirectToAction(nameof(Details), new { id = orderId });
        }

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
                var amount = orderTotal * discount.Value / 100m;

                if (discount.MaximumDiscountAmount > 0 &&
                    amount > discount.MaximumDiscountAmount)
                {
                    return discount.MaximumDiscountAmount;
                }

                return amount;
            }

            return discount.Value;
        }

        [HttpGet]
        public async Task<IActionResult> ExportToPdf(int id)
        {
            var order = await _context.Orders
                .Include(o => o.User)
                .Include(o => o.OrderDetails).ThenInclude(od => od.Product)
                .Include(o => o.Discount)
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null)
            {
                return NotFound();
            }

            var vm = new AdminOrderDetailViewModel
            {
                Id = order.Id,
                CustomerFullName = order.CustomerFullName,
                Email = order.Email,
                PhoneNumber = order.PhoneNumber,
                ShippingAddress = order.ShippingAddress,
                Status = order.Status,
                PaymentMethod = order.PaymentMethod,
                OrderDate = order.OrderDate,
                Discount = order.Discount,
                TotalBeforeDiscount = order.OrderDetails.Sum(od => od.Price * od.Quantity),
                TotalDiscountAmount = order.OrderDetails.Sum(od => od.DiscountAmount ?? 0),
                FinalTotal = order.OrderDetails.Sum(od => od.Price * od.Quantity) - order.OrderDetails.Sum(od => od.DiscountAmount ?? 0),
                OrderDetails = order.OrderDetails.ToList(),
                User = order.User
            };

            return new ViewAsPdf("Invoice", vm)
            {
                FileName = $"HoaDon_{id}.pdf",
                PageSize = Rotativa.AspNetCore.Options.Size.A5,
                PageOrientation = Rotativa.AspNetCore.Options.Orientation.Portrait
            };
        }
    }
}