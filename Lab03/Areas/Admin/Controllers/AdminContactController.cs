using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Lab03.Models;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Lab03.Data;
namespace Lab03.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = SD.Role_Admin)]
    public class AdminContactController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AdminContactController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var messages = await _context.ContactMessages.OrderByDescending(m => m.CreatedAt).ToListAsync();

            // Kiểm tra liên hệ mới
            await CheckNewContacts();

            return View(messages);
        }   

        private async Task CheckNewContacts()
        {
            var lastChecked = HttpContext.Session.GetString("LastContactCheck") ?? DateTime.MinValue.ToString();
            var lastCheckedDate = DateTime.Parse(lastChecked);

            var newContacts = await _context.ContactMessages
                .Where(c => c.CreatedAt > lastCheckedDate)
                .ToListAsync();

            foreach (var contact in newContacts)
            {
                var notification = new Notification
                {
                    Title = "Liên hệ mới từ khách hàng",
                    Message = $"{contact.Name} ({contact.Email}) đã gửi liên hệ",
                    Type = "NewContact",
                    RelatedId = contact.Id,
                    CreatedAt = DateTime.Now,
                    IsRead = false
                };

                _context.Notifications.Add(notification);
            }

            await _context.SaveChangesAsync();
            HttpContext.Session.SetString("LastContactCheck", DateTime.Now.ToString());
        }
    }
}
