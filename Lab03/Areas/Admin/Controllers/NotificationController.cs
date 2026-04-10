using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Lab03.Data;
using Lab03.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Lab03.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class NotificationController : Controller
    {
        private readonly ApplicationDbContext _context;

        public NotificationController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> GetNotifications()
        {
            // Kiểm tra sản phẩm sắp hết hạn (3 ngày)
            await CheckExpiringProducts();

            // Lấy thông báo từ database
            var notifications = await _context.Notifications
                .Where(n => !n.IsRead)
                .OrderByDescending(n => n.CreatedAt)
                .Take(10)
                .ToListAsync();

            var result = new
            {
                unreadCount = await _context.Notifications.CountAsync(n => !n.IsRead),
                notifications = notifications.Select(n => new
                {
                    id = n.Id,
                    title = n.Title,
                    message = n.Message,
                    type = n.Type,
                    isRead = n.IsRead,
                    createdAt = n.CreatedAt.ToString("yyyy-MM-ddTHH:mm:ss")
                })
            };

            return Json(result);
        }

        [HttpPost]
        public async Task<IActionResult> MarkAsRead(int id)
        {
            var notification = await _context.Notifications.FindAsync(id);
            if (notification != null)
            {
                notification.IsRead = true;
                await _context.SaveChangesAsync();
            }
            return Ok();
        }

        [HttpPost]
        public async Task<IActionResult> MarkAllAsRead()
        {
            var unreadNotifications = await _context.Notifications
                .Where(n => !n.IsRead)
                .ToListAsync();

            foreach (var notification in unreadNotifications)
            {
                notification.IsRead = true;
            }

            await _context.SaveChangesAsync();
            return Ok();
        }

        private async Task CheckExpiringProducts()
        {
            var expiringDate = DateTime.Now.AddDays(3);
            var expiringProducts = await _context.Expirations
                .Where(e => e.NgayHetHan <= expiringDate && e.NgayHetHan >= DateTime.Now)
                .ToListAsync();

            foreach (var product in expiringProducts)
            {
                // Kiểm tra xem đã có thông báo cho sản phẩm này chưa
                var existingNotification = await _context.Notifications
                    .FirstOrDefaultAsync(n =>
                        n.Type == "ExpiringProduct" &&
                        n.RelatedId == product.Id &&
                        !n.IsRead);

                if (existingNotification == null)
                {
                    var notification = new Notification
                    {
                        Title = "Sản phẩm sắp hết hạn",
                        Message = $"{product.TenSanPham} sẽ hết hạn vào {product.NgayHetHan:dd/MM/yyyy}",
                        Type = "ExpiringProduct",
                        RelatedId = product.Id,
                        CreatedAt = DateTime.Now,
                        IsRead = false
                    };

                    _context.Notifications.Add(notification);
                }
            }

            await _context.SaveChangesAsync();
        }
    }
}