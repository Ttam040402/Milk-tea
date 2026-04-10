using Microsoft.AspNetCore.Mvc;
using Lab03.Models;
using System.Threading.Tasks;
using Lab03.Data;
using Microsoft.AspNetCore.Authorization;

namespace Lab03.Controllers
{
    public class ContactController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ContactController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        [AllowAnonymous]   // ⬅ Cho phép truy cập không đăng nhập
        public IActionResult Index()
        {
            return View();
        }

        [HttpGet]
        [AllowAnonymous]   // ⬅ Cho phép vào trang thành công
        public IActionResult Success()
        {
            return View();
        }

        [HttpPost]
        [AllowAnonymous]   // ⬅ Quan trọng: gửi form không cần login
        public async Task<IActionResult> SubmitContact(ContactMessage model)
        {
            if (ModelState.IsValid)
            {
                _context.ContactMessages.Add(model);
                await _context.SaveChangesAsync();

                Console.WriteLine($"✅ Đã lưu phản hồi: {model.Name} - {model.Email}");
                return RedirectToAction("Success");
            }

            Console.WriteLine("❌ Lỗi: ModelState không hợp lệ!");
            foreach (var error in ModelState.Values.SelectMany(v => v.Errors))
            {
                Console.WriteLine($"⚠ Lỗi: {error.ErrorMessage}");
            }

            return View("Index", model); // Trả về lại trang Index
        }
    }
}