using Lab03.Models;
using Lab03.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using X.PagedList;
using X.PagedList.Extensions;
using X.PagedList.Mvc.Core;
using X.PagedList;
using Microsoft.EntityFrameworkCore;
using Lab03.Data;

namespace Lab03.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = SD.Role_Admin)]
    public class ProductController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IProductRepository _productRepository;
        private readonly ICategoryRepository _categoryRepository;
        public ProductController(ApplicationDbContext context, IProductRepository productRepository, ICategoryRepository categoryRepository)
        {
            _context = context;
            _productRepository = productRepository;
            _categoryRepository = categoryRepository;
        }

        public async Task<IActionResult> Index(int page = 1, int pageSize = 10, int? categoryId = null)
        {
            // Lấy toàn bộ sản phẩm
            var allProducts = await _productRepository.GetAllAsync();

            // Lọc theo danh mục nếu có
            if (categoryId.HasValue)
            {
                allProducts = allProducts.Where(p => p.CategoryId == categoryId.Value).ToList();
            }

            // Gán dữ liệu cho ViewBag để giữ trạng thái filter và phân trang
            var categories = await _categoryRepository.GetAllAsync();
            ViewBag.Categories = new SelectList(categories, "Id", "Name", categoryId);
            ViewBag.SelectedCategoryId = categoryId;
            ViewBag.PageSize = pageSize;

            // Đây là dòng quan trọng – phân trang đúng kiểu IPagedList
            var pagedProducts = allProducts.ToPagedList(page, pageSize);

            // Trả model đúng kiểu
            return View(pagedProducts);
        }


        // Hiển thị form thêm sản phẩm mới
        public async Task<IActionResult> Add()
        {
            var categories = await _categoryRepository.GetAllAsync();
            ViewBag.Categories = new SelectList(categories, "Id", "Name");
            return View();
        }
        // Xử lý thêm sản phẩm mới
        [HttpPost]
        public async Task<IActionResult> Add(Product product, IFormFile imageUrl)
        {
            if (imageUrl != null && imageUrl.Length > 0)
            {
                var fileName = Path.GetFileName(imageUrl.FileName);
                var path = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/images", fileName);

                using (var stream = new FileStream(path, FileMode.Create))
                {
                    await imageUrl.CopyToAsync(stream);
                }

                product.ImageUrl = "/images/" + fileName;
            }

            // Gỡ bỏ các ProductSizes không hợp lệ
            if (product.ProductSizes != null)
            {
                product.ProductSizes = product.ProductSizes
                    .Where(ps => !string.IsNullOrWhiteSpace(ps.Size) && ps.Price > 0)
                    .ToList();
            }

            if (!ModelState.IsValid)
            {
                foreach (var state in ModelState)
                {
                    foreach (var error in state.Value.Errors)
                    {
                        Console.WriteLine($"[ModelState Error] {state.Key}: {error.ErrorMessage}");
                    }
                }

                ViewBag.Categories = new SelectList(_context.Categories.ToList(), "Id", "Name");
                return View(product);
            }

            _context.Products.Add(product);
            await _context.SaveChangesAsync();

            return RedirectToAction("Index");
        }





        //[HttpPost]
        //public async Task<IActionResult> Add(Product product, IFormFile imageUrl, List<ProductSize> Sizes)
        //{
        //    if (ModelState.IsValid)
        //    {
        //        if (imageUrl != null)
        //        {
        //            // Lưu hình ảnh đại diện tham khảo bài 02 hàm SaveImage

        //            product.ImageUrl = await SaveImage(imageUrl);

        //        }
        //        await _productRepository.AddAsync(product);

        //        return RedirectToAction(nameof(Index));
        //    }
        //    // Nếu ModelState không hợp lệ, hiển thị form với dữ liệu đã nhập
        //    var categories = await _categoryRepository.GetAllAsync();
        //    ViewBag.Categories = new SelectList(categories, "Id", "Name");
        //    return View(product);
        //}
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
            var product = await _productRepository.GetByIdAsync(id);
            if (product == null)
            {
                return NotFound();
            }
            return View(product);
        }
        // Hiển thị form cập nhật sản phẩm
        public async Task<IActionResult> Update(int id)
        {
            var product = await _context.Products
                .Include(p => p.ProductSizes) // Quan trọng: include ProductSizes
                .FirstOrDefaultAsync(p => p.Id == id);

            if (product == null)
            {
                return NotFound();
            }

            var categories = await _categoryRepository.GetAllAsync();
            ViewBag.Categories = new SelectList(categories, "Id", "Name", product.CategoryId);
            return View(product);
        }
        //public async Task<IActionResult> Update(int id)
        //{
        //    var product = await _productRepository.GetByIdAsync(id);
        //    if (product == null)
        //    {
        //        return NotFound();
        //    }
        //    var categories = await _categoryRepository.GetAllAsync();
        //    ViewBag.Categories = new SelectList(categories, "Id", "Name",
        //    product.CategoryId);
        //    return View(product);
        //}
        // Xử lý cập nhật sản phẩm

        [HttpPost]
        public async Task<IActionResult> Update(int id, Product product, IFormFile imageUrl)
        {
            ModelState.Remove("ImageUrl");

            if (id != product.Id)
            {
                return NotFound();
            }

            // Xử lý ProductSizes
            if (product.ProductSizes != null)
            {
                product.ProductSizes = product.ProductSizes
                    .Where(ps => !string.IsNullOrWhiteSpace(ps.Size) && ps.Price > 0)
                    .ToList();
            }

            if (!ModelState.IsValid)
            {
                var categories = await _categoryRepository.GetAllAsync();
                ViewBag.Categories = new SelectList(categories, "Id", "Name", product.CategoryId);
                return View(product);
            }

            var existingProduct = await _context.Products
                .Include(p => p.ProductSizes)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (existingProduct == null)
            {
                return NotFound();
            }

            // Xử lý hình ảnh
            if (imageUrl != null && imageUrl.Length > 0)
            {
                var fileName = Path.GetFileName(imageUrl.FileName);
                var path = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/images", fileName);

                using (var stream = new FileStream(path, FileMode.Create))
                {
                    await imageUrl.CopyToAsync(stream);
                }
                existingProduct.ImageUrl = "/images/" + fileName;
            }

            // Cập nhật thông tin cơ bản
            existingProduct.Name = product.Name;
            existingProduct.Price = product.Price;
            existingProduct.Description = product.Description;
            existingProduct.CategoryId = product.CategoryId;

            // Xử lý ProductSizes
            _context.ProductSizes.RemoveRange(existingProduct.ProductSizes);

            if (product.ProductSizes != null && product.ProductSizes.Any())
            {
                foreach (var size in product.ProductSizes)
                {
                    size.ProductId = existingProduct.Id;
                    _context.ProductSizes.Add(size);
                }
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
        //[HttpPost]
        //public async Task<IActionResult> Update(int id, Product product,
        //IFormFile imageUrl)
        //{
        //    ModelState.Remove("ImageUrl"); // Loại bỏ xác thực ModelState cho ImageUrl
        //    if (id != product.Id)
        //    {
        //        return NotFound();
        //    }
        //    if (ModelState.IsValid)
        //    {
        //        var existingProduct = await
        //        _productRepository.GetByIdAsync(id); // Giả định có phương thức GetByIdAsync
        //                                             // Giữ nguyên thông tin hình ảnh nếu không có hình mới được tải lên
        //        if (imageUrl == null)
        //        {
        //            product.ImageUrl = existingProduct.ImageUrl;
        //        }
        //        else
        //        {
        //            // Lưu hình ảnh mới

        //            product.ImageUrl = await SaveImage(imageUrl);

        //        }
        //        // Cập nhật các thông tin khác của sản phẩm
        //        existingProduct.Name = product.Name;
        //        existingProduct.Price = product.Price;
        //        existingProduct.Description = product.Description;
        //        existingProduct.CategoryId = product.CategoryId;
        //        existingProduct.ImageUrl = product.ImageUrl;
        //        await _productRepository.UpdateAsync(existingProduct);
        //        return RedirectToAction(nameof(Index));
        //    }
        //    var categories = await _categoryRepository.GetAllAsync();
        //    ViewBag.Categories = new SelectList(categories, "Id", "Name");
        //    return View(product);
        //}
        // Hiển thị form xác nhận xóa sản phẩm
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
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            await _productRepository.DeleteAsync(id);
            return RedirectToAction(nameof(Index));
        }

    }
}
