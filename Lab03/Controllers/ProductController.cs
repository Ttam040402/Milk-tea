using Lab03.Models;
using Lab03.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Lab03.Data;
using X.PagedList;
using X.PagedList.Extensions;
namespace Lab03.Controllers
{
    public class ProductController : Controller
    {
        private readonly IProductRepository _productRepository;
        private readonly ICategoryRepository _categoryRepository;
        private readonly ApplicationDbContext _context;
        public ProductController(IProductRepository productRepository, ICategoryRepository categoryRepository, ApplicationDbContext context)
        {
            _productRepository = productRepository;
            _categoryRepository = categoryRepository;
            _context = context;
        }
        //public async Task<IActionResult> Search(string keyword, int page = 1, int pageSize = 10)
        //{
        //    var products = await _productRepository.GetAllAsync();

        //    var filtered = products
        //        .Where(p => p.Name.Contains(keyword, StringComparison.OrdinalIgnoreCase))
        //        .ToPagedList(page, pageSize); // ✅ đúng kiểu

        //    // Gửi thêm dữ liệu danh mục nếu cần dùng lại View Index
        //    var categories = await _categoryRepository.GetAllAsync();
        //    ViewBag.Categories = categories;
        //    ViewBag.SelectedCategoryId = null;
        //    ViewBag.PageSize = pageSize;

        //    return View("Index", filtered); // ✅ đúng kiểu model
        //}
        //public async Task<IActionResult> Search(string keyword, int page = 1, int pageSize = 10)
        //{
        //    var products = await _productRepository.GetAllAsync();

        //    var filtered = products
        //        .Where(p => p.Name.Contains(keyword, StringComparison.OrdinalIgnoreCase))
        //        .ToPagedList(page, pageSize);

        //    // Lấy danh sách danh mục DÀNH CHO USER (loại bỏ các danh mục đặc biệt)
        //    ViewBag.Categories = await _context.Categories
        //        .Where(c => c.Name != "Thực phẩm" && c.Name != "Dụng cụ" && c.Name != "Vật tư")
        //        .ToListAsync();

        //    ViewBag.SelectedCategoryId = null;
        //    ViewBag.PageSize = pageSize;

        //    return View("Index", filtered);
        //}
        public async Task<IActionResult> Search(string keyword, int page = 1, int pageSize = 10)
        {
            var products = await _productRepository.GetAllAsync();

            // Kiểm tra nếu keyword là null hoặc rỗng thì trả về tất cả sản phẩm
            var filtered = string.IsNullOrEmpty(keyword)
                ? products.ToPagedList(page, pageSize)
                : products
                    .Where(p => p.Name.Contains(keyword, StringComparison.OrdinalIgnoreCase))
                    .ToPagedList(page, pageSize);

            // Lấy danh sách danh mục DÀNH CHO USER (loại bỏ các danh mục đặc biệt)
            ViewBag.Categories = await _context.Categories
                .Where(c => c.Name != "Thực phẩm" && c.Name != "Dụng cụ" && c.Name != "Vật tư")
                .ToListAsync();

            ViewBag.SelectedCategoryId = null;
            ViewBag.PageSize = pageSize;

            return View("Index", filtered);
        }

  

        public IActionResult Index(int? page, int? categoryId)
        {
            var pageNumber = page ?? 1;
            var pageSize = 6;

            // Lấy danh sách sản phẩm
            var products = _context.Products
                .Include(p => p.Category)
                .AsQueryable();

            // Lọc theo categoryId nếu có
            if (categoryId.HasValue)
            {
                products = products.Where(p => p.CategoryId == categoryId.Value);
                ViewBag.SelectedCategoryId = categoryId.Value;
            }

            // Lấy danh sách danh mục DÀNH CHO USER (loại bỏ các danh mục đặc biệt)
            ViewBag.Categories = _context.Categories
                .Where(c => c.Name != "Thực phẩm" && c.Name != "Dụng cụ" && c.Name != "Vật tư")
                .ToList();

            var pagedProducts = products
                .OrderBy(p => p.Name)
                .ToPagedList(pageNumber, pageSize);

            return View(pagedProducts);
        }

        // Hiển thị form thêm sản phẩm mới
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Add()
        {
            var categories = await _categoryRepository.GetAllAsync();
            ViewBag.Categories = new SelectList(categories, "Id", "Name");
            return View();
        }
        // Xử lý thêm sản phẩm mới
        [Authorize(Roles = "Admin")]
        [HttpPost]
        public async Task<IActionResult> Add(Product product, IFormFile
        imageUrl)
        {
            if (ModelState.IsValid)
            {
                if (imageUrl != null)
                {
                    // Lưu hình ảnh đại diện tham khảo bài 02 hàm SaveImage

                    product.ImageUrl = await SaveImage(imageUrl);

                }
                await _productRepository.AddAsync(product);
                return RedirectToAction(nameof(Index));
            }
            // Nếu ModelState không hợp lệ, hiển thị form với dữ liệu đã nhập
            var categories = await _categoryRepository.GetAllAsync();
            ViewBag.Categories = new SelectList(categories, "Id", "Name");
            return View(product);
        }
        // Viết thêm hàm SaveImage (tham khảo bài 02)
        private async Task<string> SaveImage(IFormFile image)
        {
            var savePath = Path.Combine("wwwroot/images", image.FileName); // Thay đổi đường dẫn theo cấu hình của bạn
            using (var fileStream = new FileStream(savePath, FileMode.Create))
            {
                await image.CopyToAsync(fileStream);
            }
            return "/images/" + image.FileName; // Trả về đường dẫn tương đối
        }
        //Nhớ tạo folder images trong wwwroot

        // Hiển thị thông tin chi tiết sản phẩm

        public async Task<IActionResult> Display(int id)
        {

            // Lấy sản phẩm kèm size
            var product = await _context.Products
                .Include(p => p.ProductSizes)
                .FirstOrDefaultAsync(p => p.Id == id);
            if (product == null)
            {
                return NotFound();
            }
            return View(product);
        }
        // Hiển thị form cập nhật sản phẩm 
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Update(int id)
        {
            var product = await _productRepository.GetByIdAsync(id);
            if (product == null)
            {
                return NotFound();
            }
            var categories = await _categoryRepository.GetAllAsync();
            ViewBag.Categories = new SelectList(categories, "Id", "Name",
            product.CategoryId);
            return View(product);
        }
        // Xử lý cập nhật sản phẩm
        [Authorize(Roles = "Admin")]
        [HttpPost]
        public async Task<IActionResult> Update(int id, Product product,
        IFormFile imageUrl)
        {
            ModelState.Remove("ImageUrl"); // Loại bỏ xác thực ModelState cho ImageUrl
            if (id != product.Id)
            {
                return NotFound();
            }
            if (ModelState.IsValid)
            {
                var existingProduct = await
                _productRepository.GetByIdAsync(id); // Giả định có phương thức GetByIdAsync
                                                     // Giữ nguyên thông tin hình ảnh nếu không có hình mới được tải lên
                if (imageUrl == null)
                {
                    product.ImageUrl = existingProduct.ImageUrl;
                }
                else
                {
                    // Lưu hình ảnh mới

                    product.ImageUrl = await SaveImage(imageUrl);

                }
                // Cập nhật các thông tin khác của sản phẩm
                existingProduct.Name = product.Name;
                existingProduct.Price = product.Price;
                existingProduct.Description = product.Description;
                existingProduct.CategoryId = product.CategoryId;
                existingProduct.ImageUrl = product.ImageUrl;
                await _productRepository.UpdateAsync(existingProduct);
                return RedirectToAction(nameof(Index));
            }
            var categories = await _categoryRepository.GetAllAsync();
            ViewBag.Categories = new SelectList(categories, "Id", "Name");
            return View(product);
        }
        // Hiển thị form xác nhận xóa sản phẩm
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int id)
        {
            var product = await _productRepository.GetByIdAsync(id);
            if (product == null)
            {
                return NotFound();
            }
            return View(product);
        }
        // Xử lý xóa sản phẩm
        [HttpPost, ActionName("DeleteConfirmed")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            await _productRepository.DeleteAsync(id);
            return RedirectToAction(nameof(Index));
        }

    }
}
