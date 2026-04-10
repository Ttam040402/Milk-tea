using Microsoft.AspNetCore.Mvc;

namespace Lab03.Controllers

{
    public class AccountController : Controller
    {
        public IActionResult ChooseAuth()
        {
            return View();
        }

        public IActionResult Login()
        {
            return View();
        }
        public IActionResult Register()
        {
            return View();
        }

    }
}
