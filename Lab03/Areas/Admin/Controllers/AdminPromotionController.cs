using Lab03.Models;
using Microsoft.AspNetCore.Mvc;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Lab03.Data;
using Microsoft.AspNetCore.Http;

namespace Lab03.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class AdminPromotionController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AdminPromotionController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Danh sách ưu đãi
        public IActionResult Index()
        {
            var promotions = _context.Promotions.ToList();
            return View(promotions);
        }

        // GET: Thêm ưu đãi
        [HttpGet]
        public IActionResult Create()
        {
            return View();
        }

        // POST: Thêm ưu đãi
        [HttpPost]
        public IActionResult Create(Promotion promotion, IFormFile imageFile)
        {
            if (!ModelState.IsValid)
            {
                // Debug log ModelState errors
                var errors = ModelState.Values.SelectMany(v => v.Errors);
                foreach (var error in errors)
                {
                    Console.WriteLine(error.ErrorMessage);  // Log các lỗi ra console
                }
                return View(promotion);
            }

            if (imageFile != null && imageFile.Length > 0)
            {
                // Kiểm tra loại file (JPG, PNG)
                var allowedExtensions = new[] { ".jpg", ".jpeg", ".png" };
                var fileExtension = Path.GetExtension(imageFile.FileName).ToLower();

                if (!allowedExtensions.Contains(fileExtension))
                {
                    ModelState.AddModelError("", "Chỉ chấp nhận file ảnh định dạng JPG hoặc PNG.");
                    return View(promotion);
                }

                // Kiểm tra kích thước file (dưới 5MB)
                if (imageFile.Length > 5 * 1024 * 1024)
                {
                    ModelState.AddModelError("", "Kích thước file ảnh không được vượt quá 5MB.");
                    return View(promotion);
                }

                // Tạo đường dẫn lưu file
                var fileName = Path.GetFileName(imageFile.FileName);
                var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/images", fileName);

                try
                {
                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        imageFile.CopyTo(stream);
                    }

                    // Lưu đường dẫn ảnh vào DB
                    promotion.ImageUrl = "/images/" + fileName;
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", "Lỗi khi tải lên ảnh: " + ex.Message);
                    return View(promotion);
                }
            }

            // Thêm ưu đãi vào DB
            _context.Promotions.Add(promotion);
            _context.SaveChanges();
            return RedirectToAction("Index");
        }

        // GET: Sửa ưu đãi
        [HttpGet]
        public IActionResult Edit(int id)
        {
            var promotion = _context.Promotions.Find(id);
            if (promotion == null) return NotFound();
            return View(promotion);
        }

        // POST: Sửa ưu đãi
        [HttpPost]
        public IActionResult Edit(Promotion promotion)
        {
            if (ModelState.IsValid)
            {
                _context.Promotions.Update(promotion);
                _context.SaveChanges();
                return RedirectToAction("Index");
            }
            return View(promotion);
        }

        // GET: Xác nhận xóa
        [HttpGet]
        public IActionResult Delete(int id)
        {
            var promotion = _context.Promotions.Find(id);
            if (promotion == null) return NotFound();
            return View(promotion);
        }

        // POST: Xóa ưu đãi
        [HttpPost, ActionName("Delete")]
        public IActionResult DeleteConfirmed(int id)
        {
            var promotion = _context.Promotions.Find(id);
            if (promotion != null)
            {
                _context.Promotions.Remove(promotion);
                _context.SaveChanges();
            }
            return RedirectToAction("Index");
        }
    }
}
