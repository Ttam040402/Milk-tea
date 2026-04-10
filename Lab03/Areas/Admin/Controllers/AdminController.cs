using Lab03.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using Lab03.Data;
namespace Lab03.Areas.Admin.Controllers
{
    [Area("Admin")] // Controller thuộc khu vực Admin
    [Authorize(Roles = "Admin")] // Chỉ Admin có thể truy cập
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AdminController(ApplicationDbContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            return View();
        }

        public IActionResult Revenue()
        {
            var now = DateTime.Now;

            // Doanh thu theo tuần (7 ngày gần nhất)
            var doanhThuTuan = _context.OrderDetails
                .Include(od => od.Order)
                .Include(od => od.Product)
                .Where(od => od.Order.OrderDate >= now.AddDays(-7))
                .GroupBy(od => new { od.Order.OrderDate, od.Product.Name })
                .Select(g => new
                {
                    Ngay = g.Key.OrderDate,
                    TenSanPham = g.Key.Name,
                    SoLuongBan = g.Sum(od => od.Quantity),
                    DoanhThu = g.Sum(od => od.Quantity * od.Price)
                })
                .ToList() // 🔥 Chạy truy vấn SQL trước
                .Select(g => new DoanhThuViewModel
                {
                    Ngay = g.Ngay.ToString("dd/MM/yyyy"),
                    TenSanPham = g.TenSanPham,
                    SoLuongBan = g.SoLuongBan,
                    DoanhThu = g.DoanhThu
                })
                .OrderByDescending(g => g.Ngay)
                .ToList();

            // Tương tự cho doanh thu tháng
            var doanhThuThang = _context.OrderDetails
                .Include(od => od.Order)
                .Include(od => od.Product)
                .Where(od => od.Order.OrderDate.Month == now.Month && od.Order.OrderDate.Year == now.Year)
                .GroupBy(od => new { od.Order.OrderDate, od.Product.Name })
                .Select(g => new
                {
                    Ngay = g.Key.OrderDate,
                    TenSanPham = g.Key.Name,
                    SoLuongBan = g.Sum(od => od.Quantity),
                    DoanhThu = g.Sum(od => od.Quantity * od.Price)
                })
                .ToList()
                .Select(g => new DoanhThuViewModel
                {
                    Ngay = g.Ngay.ToString("dd/MM/yyyy"),
                    TenSanPham = g.TenSanPham,
                    SoLuongBan = g.SoLuongBan,
                    DoanhThu = g.DoanhThu
                })
                .OrderByDescending(g => g.Ngay)
                .ToList();

            // Tương tự cho doanh thu năm
            var doanhThuNam = _context.OrderDetails
                .Include(od => od.Order)
                .Include(od => od.Product)
                .Where(od => od.Order.OrderDate.Year == now.Year)
                .GroupBy(od => new { od.Order.OrderDate.Month, od.Product.Name })
                .Select(g => new
                {
                    Thang = g.Key.Month,
                    TenSanPham = g.Key.Name,
                    SoLuongBan = g.Sum(od => od.Quantity),
                    DoanhThu = g.Sum(od => od.Quantity * od.Price)
                })
                .ToList()
                .Select(g => new DoanhThuViewModel
                {
                    Ngay = "Tháng " + g.Thang,
                    TenSanPham = g.TenSanPham,
                    SoLuongBan = g.SoLuongBan,
                    DoanhThu = g.DoanhThu
                })
                .OrderBy(g => g.Ngay)
                .ToList();

            // Truyền dữ liệu ra View
            ViewBag.DoanhThuTuan = doanhThuTuan;
            ViewBag.DoanhThuThang = doanhThuThang;
            ViewBag.DoanhThuNam = doanhThuNam;


            ViewBag.TongDoanhThuTuan = doanhThuTuan.Sum(d => d.DoanhThu);
            ViewBag.TongDoanhThuThang = doanhThuThang.Sum(d => d.DoanhThu);
            ViewBag.TongDoanhThuNam = doanhThuNam.Sum(d => d.DoanhThu);

            return View();
        }

    }
}
