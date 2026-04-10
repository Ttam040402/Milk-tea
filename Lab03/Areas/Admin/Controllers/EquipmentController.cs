using Lab03.Data;
using Lab03.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading.Tasks;

namespace Lab03.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class EquipmentController : Controller
    {
        private readonly ApplicationDbContext _context;

        public EquipmentController(ApplicationDbContext context)
        {
            _context = context;
            SeedDefaultCategories(); // Đảm bảo có 3 danh mục mặc định
        }

        // Thêm các danh mục mặc định nếu chưa có
        private void SeedDefaultCategories()
        {
            var defaultCategories = new[] { "Thực phẩm", "Dụng cụ", "Vật tư" };
            foreach (var name in defaultCategories)
            {
                if (!_context.Categories.Any(c => c.Name == name))
                {
                    _context.Categories.Add(new Category
                    {
                        Name = name,
                        IsForUserMenu = false // Chỉ dành cho admin
                    });
                }
            }
            _context.SaveChanges();
        }

        // Load các danh mục chỉ dành cho admin (Thực phẩm, Dụng cụ, Vật tư)
        private void LoadCategories()
        {
            var categories = _context.Categories
                .Where(c => c.Name == "Thực phẩm" || c.Name == "Dụng cụ" || c.Name == "Vật tư")
                .Select(c => new SelectListItem
                {
                    Value = c.Id.ToString(),
                    Text = c.Name
                }).ToList();

            ViewBag.CategoryList = categories;
        }

        // Index: Hiển thị danh sách thiết bị, có thể lọc theo danh mục
        public async Task<IActionResult> Index(int? categoryId)
        {
            var categories = await _context.Categories
                .Where(c => c.Name == "Thực phẩm" || c.Name == "Dụng cụ" || c.Name == "Vật tư")
                .ToListAsync();

            ViewBag.CategoryList = new SelectList(categories, "Id", "Name");
            ViewBag.SelectedCategoryId = categoryId;

            var equipments = _context.Equipments.Include(e => e.Category).AsQueryable();

            if (categoryId.HasValue)
            {
                equipments = equipments.Where(e => e.CategoryId == categoryId.Value);
            }

            return View(await equipments.ToListAsync());
        }

        // Tạo thiết bị mới
        public IActionResult Create()
        {
            LoadCategories();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Equipment equipment)
        {
            if (ModelState.IsValid)
            {
                _context.Add(equipment);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Đã thêm thiết bị thành công!";
                return RedirectToAction(nameof(Index));
            }

            LoadCategories();
            return View(equipment);
        }

        // Chỉnh sửa thiết bị
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var equipment = await _context.Equipments.FindAsync(id);
            if (equipment == null) return NotFound();

            LoadCategories();
            return View(equipment);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Equipment equipment)
        {
            if (id != equipment.Id) return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(equipment);
                    await _context.SaveChangesAsync();
                    TempData["SuccessMessage"] = "Đã cập nhật thiết bị!";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!_context.Equipments.Any(e => e.Id == id)) return NotFound();
                    throw;
                }
                return RedirectToAction(nameof(Index));
            }

            LoadCategories();
            return View(equipment);
        }

        // Xem chi tiết thiết bị
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var equipment = await _context.Equipments.Include(e => e.Category)
                .FirstOrDefaultAsync(e => e.Id == id);

            if (equipment == null) return NotFound();

            return View(equipment);
        }

        // Xóa thiết bị
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var equipment = await _context.Equipments.Include(e => e.Category)
                .FirstOrDefaultAsync(e => e.Id == id);

            if (equipment == null) return NotFound();

            return View(equipment);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var equipment = await _context.Equipments.FindAsync(id);
            if (equipment != null)
            {
                _context.Equipments.Remove(equipment);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Đã xóa thiết bị thành công!";
            }
            else
            {
                TempData["ErrorMessage"] = "Thiết bị không tồn tại!";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
