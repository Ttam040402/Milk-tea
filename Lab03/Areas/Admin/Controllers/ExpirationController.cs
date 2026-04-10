using Lab03.Data;
using Lab03.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading.Tasks;

namespace Lab03.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class ExpirationController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ExpirationController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            return View(await _context.Expirations.ToListAsync());
        }

        public IActionResult Create()
        {
            return View();
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Expiration expiration)
        {
            try
            {
                if (ModelState.IsValid)
                {
                    _context.Add(expiration);
                    await _context.SaveChangesAsync();

                    if (Request.Headers["Accept"].Contains("application/json"))
                    {
                        return Json(new
                        {
                            success = true,
                            redirectUrl = Url.Action("Index"),
                            message = "Thêm mới thành công!"
                        });
                    }

                    TempData["SuccessMessage"] = "Thêm mới thành công!";
                    return RedirectToAction(nameof(Index));
                }

                if (Request.Headers["Accept"].Contains("application/json"))
                {
                    return Json(new
                    {
                        success = false,
                        message = "Dữ liệu không hợp lệ",
                        errors = ModelState.Values
                            .SelectMany(v => v.Errors)
                            .Select(e => e.ErrorMessage)
                    });
                }
            }
            catch (Exception ex)
            {
                // Ghi log lỗi ở đây
                Console.WriteLine($"Error: {ex.Message}");

                if (Request.Headers["Accept"].Contains("application/json"))
                {
                    return Json(new
                    {
                        success = false,
                        message = "Có lỗi xảy ra khi lưu dữ liệu"
                    });
                }

                ModelState.AddModelError("", "Có lỗi xảy ra khi lưu dữ liệu");
            }

            return View(expiration);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            // Xóa TempData nếu có khi vào trang Edit
            TempData.Remove("SuccessMessage");

            var item = await _context.Expirations.FindAsync(id);
            if (item == null) return NotFound();
            return View(item);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Expiration model)
        {
            if (id != model.Id) return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(model);
                    await _context.SaveChangesAsync();

                    // Chỉ set TempData khi thực sự cập nhật thành công
                    TempData["SuccessMessage"] = "Cập nhật thành công!";
                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!_context.Expirations.Any(e => e.Id == id))
                        return NotFound();
                    throw;
                }
            }
            return View(model);
        }

        public async Task<IActionResult> Delete(int id)
        {
            var item = await _context.Expirations.FindAsync(id);
            if (item == null) return NotFound();
            return View(item);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var item = await _context.Expirations.FindAsync(id);
            if (item != null)
            {
                _context.Expirations.Remove(item);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }
    }
}
