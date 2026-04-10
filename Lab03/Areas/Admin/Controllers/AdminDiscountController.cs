using Lab03.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading.Tasks;
using Lab03.Data;

namespace Lab03.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class AdminDiscountController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AdminDiscountController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Hiển thị danh sách ưu đãi
        public async Task<IActionResult> Index()
        {
            var discounts = await _context.Discounts.ToListAsync();
            return View(discounts);
        }

        // Hiển thị form tạo mới ưu đãi
        public IActionResult Create()
        {
            return View();
        }

        // Xử lý tạo mới ưu đãi
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Discount discount)
        {
            if (ModelState.IsValid)
            {
                _context.Add(discount);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(discount);
        }

        // Hiển thị form chỉnh sửa ưu đãi
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }
            var discount = await _context.Discounts.FindAsync(id);
            if (discount == null)
            {
                return NotFound();
            }
            return View(discount);
        }

        // Xử lý chỉnh sửa ưu đãi
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Discount discount)
        {
            if (id != discount.Id)
            {
                return NotFound();
            }
            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(discount);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!DiscountExists(discount.Id))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(Index));
            }
            return View(discount);
        }

        // THÊM MỚI: Ẩn/Hiện mã ưu đãi
        public async Task<IActionResult> ToggleHidden(int id)
        {
            var discount = await _context.Discounts.FindAsync(id);
            if (discount == null)
            {
                return NotFound();
            }

            discount.IsHidden = !discount.IsHidden;
            await _context.SaveChangesAsync();

            TempData["Success"] = discount.IsHidden
                ? "Đã ẩn mã ưu đãi khỏi user"
                : "Đã hiện mã ưu đãi cho user";

            return RedirectToAction(nameof(Index));
        }

        // Hiển thị trang xác nhận xóa ưu đãi
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }
            var discount = await _context.Discounts
                .FirstOrDefaultAsync(m => m.Id == id);
            if (discount == null)
            {
                return NotFound();
            }
            return View(discount);
        }

        // Xử lý xóa ưu đãi
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var discount = await _context.Discounts.FindAsync(id);
            _context.Discounts.Remove(discount);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool DiscountExists(int id)
        {
            return _context.Discounts.Any(e => e.Id == id);
        }
    }
}