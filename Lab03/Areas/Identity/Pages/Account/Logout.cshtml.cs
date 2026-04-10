using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Logging;
using Lab03.Models;

namespace Lab03.Areas.Identity.Pages.Account
{
    public class LogoutModel : PageModel
    {
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly ILogger<LogoutModel> _logger;

        public LogoutModel(SignInManager<ApplicationUser> signInManager, ILogger<LogoutModel> logger)
        {
            _signInManager = signInManager;
            _logger = logger;
        }

        public async Task<IActionResult> OnPost()
        {
            Console.WriteLine("Đăng Xuất Thất Bại"); // Kiểm tra xem có chạy không
            _logger.LogInformation("User logged out.");

            await _signInManager.SignOutAsync();

            return Redirect("~/Identity/Account/Login"); // Chuyển hướng về trang đăng nhập
        }


    }
}
