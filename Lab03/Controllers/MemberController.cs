using Lab03.Data;
using Lab03.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Lab03.Controllers
{
    public class MemberController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public MemberController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        [AllowAnonymous]   // ➜ Cho phép xem không cần login
        public async Task<IActionResult> Index()
        {
            // Nếu không đăng nhập → set mặc định
            var user = await _userManager.GetUserAsync(User);

            int totalPoints = 0;
            decimal pointValue = 0;
            MembershipTier membershipTier = GetMembershipTier(0);
            NextTierInfo? nextTierInfo = GetNextTierInfo(0);

            if (user != null)
            {
                totalPoints = await _context.CustomerPoints
                    .Where(cp => cp.UserId == user.Id)
                    .SumAsync(cp => cp.Points);

                pointValue = totalPoints * 10000;
                membershipTier = GetMembershipTier(pointValue);
                nextTierInfo = GetNextTierInfo(pointValue);
            }

            // Truyền dữ liệu qua ViewBag
            ViewBag.CurrentPoint = totalPoints;
            ViewBag.PointValue = pointValue;
            ViewBag.MembershipTier = membershipTier;
            ViewBag.NextTierInfo = nextTierInfo;

            return View();
        }

        private MembershipTier GetMembershipTier(decimal pointValue)
        {
            if (pointValue >= 2000000)
                return new MembershipTier { Name = "Kim Cương", MinValue = 2000000, Color = "#B9F2FF", Icon = "💎" };
            else if (pointValue >= 1000000)
                return new MembershipTier { Name = "Vàng", MinValue = 1000000, Color = "#FFD700", Icon = "🥇" };
            else if (pointValue >= 300000)
                return new MembershipTier { Name = "Bạc", MinValue = 300000, Color = "#C0C0C0", Icon = "🥈" };
            else
                return new MembershipTier { Name = "Đồng", MinValue = 0, Color = "#CD7F32", Icon = "🥉" };
        }

        private NextTierInfo? GetNextTierInfo(decimal pointValue)
        {
            if (pointValue >= 2000000) return null;
            else if (pointValue >= 1000000)
                return new NextTierInfo { Name = "Kim Cương", RequiredValue = 2000000, RemainingValue = 2000000 - pointValue };
            else if (pointValue >= 300000)
                return new NextTierInfo { Name = "Vàng", RequiredValue = 1000000, RemainingValue = 1000000 - pointValue };
            else
                return new NextTierInfo { Name = "Bạc", RequiredValue = 300000, RemainingValue = 300000 - pointValue };
        }
    }
    public class MembershipTier
    {
        public string Name { get; set; }
        public decimal MinValue { get; set; }
        public string Color { get; set; }
        public string Icon { get; set; }
    }

    public class NextTierInfo
    {
        public string Name { get; set; }
        public decimal RequiredValue { get; set; }
        public decimal RemainingValue { get; set; }
    }
}
