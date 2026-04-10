using Lab03.Data;
using Lab03.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using X.PagedList.Extensions;

namespace Lab03.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class AdminCustomerPointController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AdminCustomerPointController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Hàm tính điểm: mỗi 10.000 VNĐ = 1 điểm
        public int CalculatePoints(decimal totalAmount)
        {
            return (int)(totalAmount / 10000);
        }

        // GET: AdminCustomerPoint/Index

        public IActionResult Index(string searchPhoneNumber, int? page, int pageSize = 10)
        {
            // Lấy RoleId của Customer
            var customerRoleId = _context.Roles
                .Where(r => r.Name == SD.Role_Customer)
                .Select(r => r.Id)
                .FirstOrDefault();

            // Lấy danh sách user là Customer
            var query = from u in _context.Users
                        join ur in _context.UserRoles on u.Id equals ur.UserId
                        where ur.RoleId == customerRoleId
                        select u;

            // Tìm theo SĐT
            if (!string.IsNullOrEmpty(searchPhoneNumber))
            {
                query = query.Where(x => x.PhoneNumber.Contains(searchPhoneNumber));
            }

            var users = query.ToList();
            var customerPoints = new List<CustomerPoint>();

            foreach (var user in users)
            {
                // Chỉ tính đơn đã giao
                var orders = _context.Orders
                    .Where(o => o.UserId == user.Id && o.Status == "Đã giao")
                    .ToList();

                int orderPoints = orders.Sum(o => CalculatePoints(o.FinalTotal));

                int manualPoints = _context.CustomerPoints
                    .Where(p => p.UserId == user.Id &&
                                p.Reason != "Tổng điểm tích lũy từ đơn hàng đã giao")
                    .Sum(p => p.Points);

                int totalPoints = orderPoints + manualPoints;
                user.Point = totalPoints;

                _context.Users.Update(user);

                customerPoints.Add(new CustomerPoint
                {
                    UserId = user.Id,
                    User = user,
                    Points = totalPoints,
                    Reason = "Tổng điểm tích lũy từ đơn hàng đã giao",
                    Date = DateTime.Now
                });
            }

            _context.SaveChanges();

            // Phân trang
            int pageNumber = page ?? 1;
            var pagedList = customerPoints.ToPagedList(pageNumber, pageSize);

            ViewBag.CurrentPageSize = pageSize;
            return View(pagedList);
        }

        // GET: Hiển thị form trừ điểm
        public IActionResult SubtractPointsForm(string userId)
        {
            var user = _context.Users.FirstOrDefault(u => u.Id == userId);
            if (user == null)
            {
                return NotFound();
            }

            return View(user);
        }

        // POST: Thực hiện trừ điểm
        [HttpPost]
        public IActionResult SubtractPoints(string userId, int points, string reason)
        {
            var user = _context.Users.FirstOrDefault(u => u.Id == userId);
            if (user != null)
            {
                // Đảm bảo không trừ vượt quá số điểm hiện tại
                if (user.Point < points)
                {
                    TempData["ErrorMessage"] = "Số điểm trừ lớn hơn điểm hiện có.";
                    return RedirectToAction("SubtractPointsForm", new { userId });
                }

                user.Point -= points;
                _context.Users.Update(user);

                // Ghi lại lịch sử trừ điểm
                var customerPoint = new CustomerPoint
                {
                    UserId = userId,
                    Points = -points, // Dấu âm để hiển thị điểm bị trừ
                    Reason = reason,
                    Date = DateTime.Now
                };

                _context.CustomerPoints.Add(customerPoint);
                _context.SaveChanges();
            }

            return RedirectToAction("Index");
        }

        // Action thêm điểm thủ công
        [HttpPost]
        public IActionResult AddPoints(string userId, int points, string reason)
        {
            var user = _context.Users.FirstOrDefault(u => u.Id == userId);
            if (user != null)
            {
                // Cộng thêm điểm vào user
                user.Point += points;
                _context.Users.Update(user);

                // Ghi lại lịch sử điểm
                var customerPoint = new CustomerPoint
                {
                    UserId = userId,
                    Points = points,
                    Reason = reason,
                    Date = DateTime.Now
                };

                _context.CustomerPoints.Add(customerPoint);
                _context.SaveChanges();
            }

            return RedirectToAction("Index");
        }

        // Action để hiển thị form thêm điểm
        public IActionResult AddPointsForm(string userId)
        {
            var user = _context.Users.FirstOrDefault(u => u.Id == userId);
            if (user == null)
            {
                return NotFound();
            }

            // Trả về View với thông tin người dùng
            return View(user);
        }
        public IActionResult History(string userId)
        {
            var user = _context.Users.FirstOrDefault(u => u.Id == userId);
            if (user == null)
            {
                return NotFound();
            }

            var history = _context.CustomerPoints
                .Where(p => p.UserId == userId)
                .OrderByDescending(p => p.Date)
                .ToList();

            ViewBag.User = user;
            return View(history);
        }

    }
}
