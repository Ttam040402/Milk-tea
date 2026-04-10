
using Microsoft.AspNetCore.Mvc;
using Lab03.Models;
using System.Linq;
using Lab03.Data; // Sửa lại theo namespace của AppDbContext

namespace Lab03.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class SupplierController : Controller
    {
        private readonly ApplicationDbContext _context;

        public SupplierController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Hiển thị danh sách nhà cung cấp
        public IActionResult Supplier()
        {
            var suppliers = _context.Suppliers.ToList();
            return View(suppliers);
        }

        // Tạo mới nhà cung cấp
        [HttpPost]
        public IActionResult Create(Supplier supplier)
        {
            _context.Suppliers.Add(supplier);
            _context.SaveChanges();
            return RedirectToAction("Supplier");
        }

        // Sửa nhà cung cấp
        [HttpPost]
        public IActionResult Edit(Supplier supplier)
        {
            var existing = _context.Suppliers.Find(supplier.Id);
            if (existing != null)
            {
                existing.Name = supplier.Name;
                existing.Address = supplier.Address;
                existing.Phone = supplier.Phone;
                existing.OrderDate = supplier.OrderDate;
                existing.DeliveryDate = supplier.DeliveryDate;
                _context.SaveChanges();
            }
            return RedirectToAction("Supplier");
        }

        // Xoá nhà cung cấp
        [HttpPost]
        public IActionResult Delete(int id)
        {
            var supplier = _context.Suppliers.Find(id);
            if (supplier != null)
            {
                _context.Suppliers.Remove(supplier);
                _context.SaveChanges();
            }
            return RedirectToAction("Supplier");
        }
    }
}

