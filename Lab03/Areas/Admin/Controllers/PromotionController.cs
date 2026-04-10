using Microsoft.AspNetCore.Mvc;
using System.Linq;
using Lab03.Models;
using Lab03.Data;

namespace Lab03.Areas.Admin.Controllers
{
    public class PromotionController : Controller
    {
        private readonly ApplicationDbContext _context;

        public PromotionController(ApplicationDbContext context)
        {
            _context = context;
        }
        public List<Promotion> promotions = new List<Promotion>
         {
             new Promotion { Id = 1, Title = "Giảm 20% cho thành viên mới", Description = "Khách hàng đăng ký thành viên lần đầu sẽ nhận ngay ưu đãi 20%.", ImageUrl = "/images/UuDai4.png" },
             new Promotion { Id = 2, Title = "Mua 4 tặng 1 ", Description = "Mua 4 ly trà sữa bất kỳ tặng ngay 1 ly trà trái cây", ImageUrl = "/images/UuDai2.png" },
             new Promotion { Id = 3, Title = "Mua 2 Tặng 1", Description = "Mua 2 ly trà sữa tặng 1 phần bánh ngọt", ImageUrl = "/images/000.png" },
             new Promotion { Id = 4, Title = "Giảm 20% - Cho các loại trà", Description = "Từ 14h đến 17h, Thứ 7 hàng tuần", ImageUrl = "/images/UuDai1.png" },
             new Promotion { Id = 5, Title = "Tích điểm đổi quà", Description = "Mỗi 10.000đ chi tiêu = 1 điểm thưởng, tích điểm đổi quà hấp dẫn.", ImageUrl = "/images/UuDai5.png" },
             new Promotion { Id = 6, Title = "Mua 1 tặng 1", Description = "Mua 1 ly trà sữa, tặng 1 ly miễn phí. Áp dụng vào thứ 3 hàng tuần", ImageUrl = "/images/UuDai3.png" }
         };

        // Hiển thị danh sách ưu đãi từ database
        public IActionResult Index()
        {
            var promotions = _context.Promotions.ToList();
            return View(promotions);
        }

        // Hiển thị chi tiết một ưu đãi dựa vào ID
        public IActionResult Details(int id)
        {
            var promotion = _context.Promotions.FirstOrDefault(p => p.Id == id);
            if (promotion == null)
            {
                return NotFound();
            }
            return View(promotion);
        }

    }
}
