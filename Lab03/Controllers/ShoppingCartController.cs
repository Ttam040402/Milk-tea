using Lab03.Extensions;
using Lab03.Models;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http;
using Lab03.Data;
using Lab03.Services;
using System.Text.Json;

namespace Lab03.Controllers
{
    [Authorize]
    public class ShoppingCartController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IPaymentService _paymentService;
        private readonly IConfiguration _configuration;

        public ShoppingCartController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            IPaymentService paymentService,
            IConfiguration configuration)
        {
            _context = context;
            _userManager = userManager;
            _paymentService = paymentService;
            _configuration = configuration;
        }

        [Authorize]
        [HttpPost]
        public IActionResult AddToCart(int productId, int quantity, int? productSizeId = null)
        {
            var product = GetProductFromDatabase(productId);
            if (product == null)
            {
                return NotFound();
            }

            decimal price = product.Price;
            string sizeName = "";

            if (productSizeId.HasValue)
            {
                var productSize = _context.ProductSizes
                    .FirstOrDefault(ps => ps.Id == productSizeId.Value && ps.ProductId == productId);

                if (productSize != null)
                {
                    price = productSize.Price;
                    sizeName = productSize.Size;
                }
            }

            var cartItem = new CartItem
            {
                ProductId = productId,
                Name = product.Name + (string.IsNullOrEmpty(sizeName) ? "" : $" ({sizeName})"),
                Price = price,
                Quantity = quantity,
                ProductSizeId = productSizeId
            };

            var cart = HttpContext.Session.GetObjectFromJson<ShoppingCart>("Cart") ?? new ShoppingCart();
            cart.AddItem(cartItem);
            HttpContext.Session.SetObjectAsJson("Cart", cart);

            int cartItemCount = cart.Items.Sum(item => item.Quantity);

            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                return Json(new { success = true, cartItemCount = cartItemCount });
            }

            return RedirectToAction("Index");
        }

        public IActionResult RemoveFromCart(int productId)
        {
            var cart = HttpContext.Session.GetObjectFromJson<ShoppingCart>("Cart");
            if (cart != null)
            {
                cart.RemoveItem(productId);
                HttpContext.Session.SetObjectAsJson("Cart", cart);

                if (!cart.Items.Any())
                {
                    HttpContext.Session.Remove("Cart");
                }
            }

            int cartItemCount = cart?.Items.Sum(item => item.Quantity) ?? 0;

            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                return Json(new { success = true, cartItemCount = cartItemCount });
            }

            return RedirectToAction("Index");
        }

        public IActionResult Index()
        {
            var cart = HttpContext.Session.GetObjectFromJson<ShoppingCart>("Cart") ?? new ShoppingCart();
            return View(cart);
        }

        // ========== PHẦN THANH TOÁN COD (GIỮ NGUYÊN) ==========
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Checkout(Order order, string discountCode = null)
        {
            var cart = HttpContext.Session.GetObjectFromJson<ShoppingCart>("Cart");
            if (cart == null || !cart.Items.Any())
            {
                return RedirectToAction("Index");
            }

            var selectedItems = cart.Items.Where(i => i.IsSelected).ToList();
            if (!selectedItems.Any())
            {
                return RedirectToAction("Index");
            }

            var user = await _userManager.GetUserAsync(User);
            order.UserId = user.Id;
            order.OrderDate = DateTime.UtcNow;
            order.DiscountCode = discountCode ?? string.Empty;
            order.PaymentStatus = "Paid"; // COD tự động coi là đã thanh toán

            decimal totalBeforeDiscount = selectedItems.Sum(i => i.Price * i.Quantity);
            decimal discountAmount = 0;

            // Xử lý mã giảm giá
            if (!string.IsNullOrEmpty(discountCode))
            {
                var discount = await _context.Discounts
                    .FirstOrDefaultAsync(d => d.Code == discountCode &&
                                           d.IsActive &&
                                           d.StartDate <= DateTime.Now &&
                                           d.EndDate >= DateTime.Now);

                if (discount != null && totalBeforeDiscount >= discount.MinimumOrderValue)
                {
                    if (discount.Type == DiscountType.Percentage)
                    {
                        discountAmount = totalBeforeDiscount * (discount.Value / 100);
                        if (discount.MaximumDiscountAmount > 0 && discountAmount > discount.MaximumDiscountAmount)
                        {
                            discountAmount = discount.MaximumDiscountAmount;
                        }
                    }
                    else
                    {
                        discountAmount = discount.Value;
                    }

                    discount.UsageCount++;
                    _context.Discounts.Update(discount);
                    order.DiscountCode = discount.Code;
                }
            }

            order.TotalBeforeDiscount = totalBeforeDiscount;
            order.TotalDiscountAmount = discountAmount;
            order.FinalTotal = totalBeforeDiscount - discountAmount;
            order.TotalPrice = order.FinalTotal;

            order.OrderDetails = selectedItems.Select(i => new OrderDetail
            {
                ProductId = i.ProductId,
                Quantity = i.Quantity,
                Price = i.Price
            }).ToList();

            _context.Orders.Add(order);
            await _context.SaveChangesAsync();

            // Xóa các item đã thanh toán khỏi giỏ hàng
            cart.Items.RemoveAll(i => i.IsSelected);
            if (cart.Items.Any())
                HttpContext.Session.SetObjectAsJson("Cart", cart);
            else
                HttpContext.Session.Remove("Cart");

            // ⚠️ SỬA ĐÂY: Trả về redirect thay vì View
            return RedirectToAction("OrderCompleted", new { orderId = order.Id });
        }
        //public IActionResult Checkout()
        //{
        //    var cart = HttpContext.Session.GetObjectFromJson<ShoppingCart>("Cart") ?? new ShoppingCart();
        //    var selectedItems = cart.Items.Where(i => i.IsSelected).ToList();

        //    if (!selectedItems.Any())
        //    {
        //        return RedirectToAction("Index");
        //    }

        //    var checkoutCart = new ShoppingCart { Items = selectedItems };
        //    ViewBag.Cart = checkoutCart;
        //    return View(new Order());
        //}
        [Authorize]
        [HttpGet]
        public async Task<IActionResult> Checkout()
        {
            var cart = HttpContext.Session.GetObjectFromJson<ShoppingCart>("Cart") ?? new ShoppingCart();
            var selectedItems = cart.Items.Where(i => i.IsSelected).ToList();

            if (!selectedItems.Any())
            {
                return RedirectToAction("Index");
            }

            // Lấy thông tin user
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            // Lấy danh sách địa chỉ đã lưu
            var savedAddresses = await _context.ShippingAddresses
                .Where(a => a.UserId == user.Id)
                .OrderByDescending(a => a.IsDefault)
                .ThenByDescending(a => a.CreatedAt)
                .ToListAsync();

            // Lấy danh sách mã giảm giá khả dụng
            var totalAmount = selectedItems.Sum(i => i.Price * i.Quantity);
            var availableDiscounts = await _context.Discounts
                .Where(d => d.IsActive &&
                           d.StartDate <= DateTime.Now &&
                           d.EndDate >= DateTime.Now &&
                           d.MinimumOrderValue <= totalAmount)
                .OrderBy(d => d.MinimumOrderValue)
                .ToListAsync();

            var checkoutCart = new ShoppingCart { Items = selectedItems };

            ViewBag.Cart = checkoutCart;
            ViewBag.CurrentUser = user;
            ViewBag.SavedAddresses = savedAddresses;
            ViewBag.AvailableDiscounts = availableDiscounts;

            return View(new Order());
        }

        // ========== PHẦN THANH TOÁN QR (BANKING/MOMO) ==========

        // Tạo đơn hàng chờ thanh toán online
        //[HttpPost]
        //public async Task<IActionResult> CreatePendingOrder([FromBody] Order order)
        //{
        //    try
        //    {
        //        var cart = HttpContext.Session.GetObjectFromJson<ShoppingCart>("Cart");
        //        if (cart == null || !cart.Items.Any())
        //            return Json(new { success = false, message = "Giỏ hàng trống" });

        //        var selectedItems = cart.Items.Where(i => i.IsSelected).ToList();
        //        if (!selectedItems.Any())
        //            return Json(new { success = false, message = "Chưa chọn sản phẩm" });

        //        if (string.IsNullOrEmpty(order.PaymentMethod))
        //            return Json(new { success = false, message = "Chưa chọn phương thức thanh toán" });

        //        var user = await _userManager.GetUserAsync(User);

        //        decimal totalBeforeDiscount = selectedItems.Sum(i => i.Price * i.Quantity);
        //        decimal discountAmount = 0;

        //        if (!string.IsNullOrEmpty(order.DiscountCode))
        //        {
        //            var discount = await _context.Discounts
        //                .FirstOrDefaultAsync(d => d.Code == order.DiscountCode && d.IsActive &&
        //                                       d.StartDate <= DateTime.Now && d.EndDate >= DateTime.Now);

        //            if (discount != null && totalBeforeDiscount >= discount.MinimumOrderValue)
        //            {
        //                if (discount.Type == DiscountType.Percentage)
        //                {
        //                    discountAmount = totalBeforeDiscount * (discount.Value / 100);
        //                    if (discount.MaximumDiscountAmount > 0 && discountAmount > discount.MaximumDiscountAmount)
        //                        discountAmount = discount.MaximumDiscountAmount;
        //                }
        //                else
        //                    discountAmount = discount.Value;
        //            }
        //        }

        //        decimal finalTotal = totalBeforeDiscount - discountAmount;

        //        // LƯU VÀO SESSION THAY VÌ DB
        //        var sessionKey = $"PendingOrder_{Guid.NewGuid()}";

        //        var pendingData = new
        //        {
        //            UserId = user.Id,
        //            CustomerFullName = order.CustomerFullName,
        //            PhoneNumber = order.PhoneNumber,
        //            Email = order.Email,
        //            ShippingAddress = order.ShippingAddress,
        //            PaymentMethod = order.PaymentMethod,
        //            Notes = order.Notes ?? "",
        //            DiscountCode = order.DiscountCode ?? "",
        //            TotalBeforeDiscount = totalBeforeDiscount,
        //            TotalDiscountAmount = discountAmount,
        //            FinalTotal = finalTotal,
        //            OrderItems = selectedItems.Select(i => new
        //            {
        //                ProductId = i.ProductId,
        //                Quantity = i.Quantity,
        //                Price = i.Price
        //            }).ToList()
        //        };

        //        HttpContext.Session.SetObjectAsJson(sessionKey, pendingData);
        //        Console.WriteLine($"✅ Lưu pending order: {sessionKey}");

        //        // Tạo QR
        //        string qrUrl = GenerateQRCodeWithSession(order.PaymentMethod, finalTotal, sessionKey);

        //        return Json(new
        //        {
        //            success = true,
        //            sessionKey = sessionKey,
        //            qrCodeUrl = qrUrl,
        //            amount = finalTotal
        //        });
        //    }
        //    catch (Exception ex)
        //    {
        //        Console.WriteLine($"❌ CreatePendingOrder: {ex.Message}");
        //        return Json(new { success = false, message = ex.Message });
        //    }
        //}
        //[HttpPost]
        //public async Task<IActionResult> CreatePendingOrder([FromBody] Order order)
        //{
        //    try
        //    {
        //        var cart = HttpContext.Session.GetObjectFromJson<ShoppingCart>("Cart");
        //        if (cart == null || !cart.Items.Any())
        //            return Json(new { success = false, message = "Giỏ hàng trống" });

        //        var selectedItems = cart.Items.Where(i => i.IsSelected).ToList();
        //        if (!selectedItems.Any())
        //            return Json(new { success = false, message = "Chưa chọn sản phẩm" });

        //        if (string.IsNullOrEmpty(order.PaymentMethod))
        //            return Json(new { success = false, message = "Chưa chọn phương thức thanh toán" });

        //        var user = await _userManager.GetUserAsync(User);

        //        decimal totalBeforeDiscount = selectedItems.Sum(i => i.Price * i.Quantity);
        //        decimal discountAmount = 0;

        //        if (!string.IsNullOrEmpty(order.DiscountCode))
        //        {
        //            var discount = await _context.Discounts
        //                .FirstOrDefaultAsync(d => d.Code == order.DiscountCode && d.IsActive &&
        //                                       d.StartDate <= DateTime.Now && d.EndDate >= DateTime.Now);

        //            if (discount != null && totalBeforeDiscount >= discount.MinimumOrderValue)
        //            {
        //                if (discount.Type == DiscountType.Percentage)
        //                {
        //                    discountAmount = totalBeforeDiscount * (discount.Value / 100);
        //                    if (discount.MaximumDiscountAmount > 0 && discountAmount > discount.MaximumDiscountAmount)
        //                        discountAmount = discount.MaximumDiscountAmount;
        //                }
        //                else
        //                    discountAmount = discount.Value;
        //            }
        //        }

        //        decimal finalTotal = totalBeforeDiscount - discountAmount;

        //        // Tạo session key duy nhất
        //        var orderCode = $"DH{DateTime.Now:yyyyMMddHHmmssfff}";
        //        var sessionKey = $"PendingOrder_{orderCode}";

        //        // ✅ SỬA: Lưu thành object class thay vì anonymous object
        //        var pendingData = new PendingOrderData
        //        {
        //            UserId = user.Id,
        //            CustomerFullName = order.CustomerFullName,
        //            PhoneNumber = order.PhoneNumber,
        //            Email = order.Email,
        //            ShippingAddress = order.ShippingAddress,
        //            PaymentMethod = order.PaymentMethod,
        //            Notes = order.Notes ?? "",
        //            DiscountCode = order.DiscountCode ?? "",
        //            TotalBeforeDiscount = totalBeforeDiscount,
        //            TotalDiscountAmount = discountAmount,
        //            FinalTotal = finalTotal,
        //            OrderItems = selectedItems.Select(i => new PendingOrderItem
        //            {
        //                ProductId = i.ProductId,
        //                Quantity = i.Quantity,
        //                Price = i.Price
        //            }).ToList()
        //        };

        //        HttpContext.Session.SetObjectAsJson(sessionKey, pendingData);
        //        Console.WriteLine($"✅ Lưu pending order: {sessionKey}");

        //        // Tạo QR
        //        string qrUrl = GenerateQRCodeWithSession(order.PaymentMethod, finalTotal, sessionKey);

        //        return Json(new
        //        {
        //            success = true,
        //            sessionKey = sessionKey,
        //            qrCodeUrl = qrUrl,
        //            amount = finalTotal
        //        });
        //    }
        //    catch (Exception ex)
        //    {
        //        Console.WriteLine($"❌ CreatePendingOrder: {ex.Message}");
        //        Console.WriteLine($"❌ Stack: {ex.StackTrace}");
        //        return Json(new { success = false, message = ex.Message });
        //    }
        //}
        [HttpPost]
        [Authorize]
        public async Task<IActionResult> CreatePendingOrder([FromBody] CheckoutRequest request)
        {
            try
            {
                var cart = HttpContext.Session.GetObjectFromJson<ShoppingCart>("Cart");
                if (cart == null || !cart.Items.Any())
                    return Json(new { success = false, message = "Giỏ hàng trống" });

                var selectedItems = cart.Items.Where(i => i.IsSelected).ToList();
                if (!selectedItems.Any())
                    return Json(new { success = false, message = "Chưa chọn sản phẩm" });

                var user = await _userManager.GetUserAsync(User);

                // Lưu địa chỉ mới nếu được yêu cầu
                if (request.SaveNewAddress && string.IsNullOrEmpty(request.ShippingAddressId))
                {
                    var newAddress = new ShippingAddress
                    {
                        UserId = user.Id,
                        ReceiverName = request.CustomerFullName,
                        ReceiverPhone = request.PhoneNumber,
                        FullAddress = request.ShippingAddress,
                        IsDefault = false,
                        CreatedAt = DateTime.Now
                    };

                    _context.ShippingAddresses.Add(newAddress);
                    await _context.SaveChangesAsync();
                }

                decimal totalBeforeDiscount = selectedItems.Sum(i => i.Price * i.Quantity);
                decimal discountAmount = 0;

                if (!string.IsNullOrEmpty(request.DiscountCode))
                {
                    var discount = await _context.Discounts
                        .FirstOrDefaultAsync(d => d.Code == request.DiscountCode && d.IsActive &&
                                               d.StartDate <= DateTime.Now && d.EndDate >= DateTime.Now);

                    if (discount != null && totalBeforeDiscount >= discount.MinimumOrderValue)
                    {
                        if (discount.Type == DiscountType.Percentage)
                        {
                            discountAmount = totalBeforeDiscount * (discount.Value / 100);
                            if (discount.MaximumDiscountAmount > 0 && discountAmount > discount.MaximumDiscountAmount)
                                discountAmount = discount.MaximumDiscountAmount;
                        }
                        else
                            discountAmount = discount.Value;
                    }
                }

                decimal finalTotal = totalBeforeDiscount - discountAmount;

                var orderCode = $"DH{DateTime.Now:yyyyMMddHHmmssfff}";
                var sessionKey = $"PendingOrder_{orderCode}";

                var pendingData = new PendingOrderData
                {
                    UserId = user.Id,
                    CustomerFullName = request.CustomerFullName,
                    PhoneNumber = request.PhoneNumber,
                    Email = request.Email,
                    ShippingAddress = request.ShippingAddress,
                    PaymentMethod = request.PaymentMethod,
                    Notes = request.Notes ?? "",
                    DiscountCode = request.DiscountCode ?? "",
                    TotalBeforeDiscount = totalBeforeDiscount,
                    TotalDiscountAmount = discountAmount,
                    FinalTotal = finalTotal,
                    OrderItems = selectedItems.Select(i => new PendingOrderItem
                    {
                        ProductId = i.ProductId,
                        Quantity = i.Quantity,
                        Price = i.Price
                    }).ToList()
                };

                HttpContext.Session.SetObjectAsJson(sessionKey, pendingData);

                string qrUrl = GenerateQRCodeWithSession(request.PaymentMethod, finalTotal, sessionKey);

                return Json(new
                {
                    success = true,
                    sessionKey = sessionKey,
                    qrCodeUrl = qrUrl,
                    amount = finalTotal
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ CreatePendingOrder: {ex.Message}");
                return Json(new { success = false, message = ex.Message });
            }
        }
        // Tạo QR Code thanh toán
        private string GenerateQRCodeWithSession(string paymentMethod, decimal amount, string sessionKey)
        {
            var bankId = _configuration["Payment:Banking:BankId"];
            var accountNo = _configuration["Payment:Banking:AccountNo"];
            var accountName = _configuration["Payment:Banking:AccountName"];
            var amountStr = amount.ToString("0");
            var template = "compact";
            var orderCode = sessionKey.Replace("PendingOrder_", "");

            Console.WriteLine($"🎨 Tạo QR: Bank={bankId}, Amount={amountStr}, Session={sessionKey}");

            if (paymentMethod == "banking")
            {
                string qrUrl = $"https://img.vietqr.io/image/{bankId}-{accountNo}-{template}.png?amount={amountStr}&addInfo={orderCode}&accountName={accountName}"; return qrUrl;
            }
            else if (paymentMethod == "momo")
            {
                string momoPhone = "0987654321";
                return $"https://api.qrserver.com/v1/create-qr-code/?size=300x300&data=2|99|{momoPhone}|{accountName}|0123456789|0|0|{amountStr}|{sessionKey}";
            }

            return "";
        }
        // Kiểm tra trạng thái thanh toán TỰ ĐỘNG
        [HttpGet]
        //public async Task<IActionResult> CheckPaymentStatus(string sessionKey)
        //{
        //    try
        //    {
        //        Console.WriteLine($"🔍 Check payment: {sessionKey}");

        //        var pendingData = HttpContext.Session.GetObjectFromJson<dynamic>(sessionKey);
        //        if (pendingData == null)
        //        {
        //            Console.WriteLine($"❌ Session không tồn tại");
        //            return Json(new { isPaid = false, message = "Session hết hạn" });
        //        }

        //        decimal finalTotal = pendingData.FinalTotal;
        //        string paymentMethod = pendingData.PaymentMethod;

        //        Console.WriteLine($"💰 Amount: {finalTotal:N0}, Method: {paymentMethod}");

        //        bool isPaid = false;

        //        if (paymentMethod == "banking")
        //        {
        //            isPaid = await _paymentService.CheckBankingTransaction(sessionKey, finalTotal);
        //        }

        //        // NẾU ĐÃ THANH TOÁN → LƯU VÀO DB
        //        if (isPaid)
        //        {
        //            Console.WriteLine($"💾 Lưu order vào DB...");

        //            var cart = HttpContext.Session.GetObjectFromJson<ShoppingCart>("Cart");
        //            if (cart == null)
        //                return Json(new { isPaid = false, message = "Giỏ hàng hết hạn" });

        //            var order = new Order
        //            {
        //                UserId = pendingData.UserId,
        //                CustomerFullName = pendingData.CustomerFullName,
        //                PhoneNumber = pendingData.PhoneNumber,
        //                Email = pendingData.Email,
        //                ShippingAddress = pendingData.ShippingAddress,
        //                PaymentMethod = paymentMethod,
        //                Notes = pendingData.Notes ?? "",
        //                DiscountCode = pendingData.DiscountCode ?? "",
        //                OrderDate = DateTime.UtcNow,
        //                TotalBeforeDiscount = pendingData.TotalBeforeDiscount,
        //                TotalDiscountAmount = pendingData.TotalDiscountAmount,
        //                FinalTotal = finalTotal,
        //                TotalPrice = finalTotal,
        //                PaymentStatus = "Paid"
        //            };

        //            order.OrderDetails = new List<OrderDetail>();
        //            foreach (var item in pendingData.OrderItems)
        //            {
        //                order.OrderDetails.Add(new OrderDetail
        //                {
        //                    ProductId = (int)item.ProductId,
        //                    Quantity = (int)item.Quantity,
        //                    Price = (decimal)item.Price
        //                });
        //            }

        //            _context.Orders.Add(order);
        //            await _context.SaveChangesAsync();

        //            Console.WriteLine($"✅ Order #{order.Id} đã lưu");

        //            // Xóa giỏ hàng
        //            cart.Items.RemoveAll(i => i.IsSelected);
        //            if (cart.Items.Any())
        //                HttpContext.Session.SetObjectAsJson("Cart", cart);
        //            else
        //                HttpContext.Session.Remove("Cart");

        //            // Xóa session
        //            HttpContext.Session.Remove(sessionKey);

        //            return Json(new { isPaid = true, orderId = order.Id, message = "Thanh toán thành công!" });
        //        }

        //        return Json(new { isPaid = false, message = "Chưa nhận được thanh toán" });
        //    }
        //    catch (Exception ex)
        //    {
        //        Console.WriteLine($"❌ CheckPaymentStatus: {ex.Message}\n{ex.StackTrace}");
        //        return Json(new { isPaid = false, message = $"Lỗi: {ex.Message}" });
        //    }
        //}
        [HttpGet]
        public async Task<IActionResult> CheckPaymentStatus(string sessionKey)
        {
            try
            {
                Console.WriteLine($"🔍 Check payment: {sessionKey}");

                // ✅ SỬA: Deserialize thành class cụ thể thay vì dynamic
                var pendingData = HttpContext.Session.GetObjectFromJson<PendingOrderData>(sessionKey);

                if (pendingData == null)
                {
                    Console.WriteLine($"❌ Session không tồn tại: {sessionKey}");
                    return Json(new { isPaid = false, message = "Session hết hạn" });
                }

                Console.WriteLine($"💰 Amount: {pendingData.FinalTotal:N0}, Method: {pendingData.PaymentMethod}");

                bool isPaid = false;

                // Kiểm tra thanh toán qua Casso
                if (pendingData.PaymentMethod == "banking")
                {
                    isPaid = await _paymentService.CheckBankingTransaction(sessionKey, pendingData.FinalTotal);
                    Console.WriteLine($"🏦 Kết quả check Casso: {isPaid}");
                }
                else if (pendingData.PaymentMethod == "momo")
                {
                    // TODO: Implement MoMo check nếu cần
                    Console.WriteLine($"⚠️ MoMo chưa hỗ trợ check tự động");
                }

                // ✅ NẾU ĐÃ THANH TOÁN → LƯU VÀO DB
                if (isPaid)
                {
                    Console.WriteLine($"💾 Đang lưu order vào DB...");

                    var cart = HttpContext.Session.GetObjectFromJson<ShoppingCart>("Cart");
                    if (cart == null)
                    {
                        Console.WriteLine($"❌ Cart không tồn tại");
                        return Json(new { isPaid = false, message = "Giỏ hàng hết hạn" });
                    }

                    var order = new Order
                    {
                        UserId = pendingData.UserId,
                        CustomerFullName = pendingData.CustomerFullName,
                        PhoneNumber = pendingData.PhoneNumber,
                        Email = pendingData.Email,
                        ShippingAddress = pendingData.ShippingAddress,
                        PaymentMethod = pendingData.PaymentMethod,
                        Notes = pendingData.Notes,
                        DiscountCode = pendingData.DiscountCode,
                        OrderDate = DateTime.UtcNow,
                        TotalBeforeDiscount = pendingData.TotalBeforeDiscount,
                        TotalDiscountAmount = pendingData.TotalDiscountAmount,
                        FinalTotal = pendingData.FinalTotal,
                        TotalPrice = pendingData.FinalTotal,
                        PaymentStatus = "Paid"
                    };

                    order.OrderDetails = new List<OrderDetail>();
                    foreach (var item in pendingData.OrderItems)
                    {
                        order.OrderDetails.Add(new OrderDetail
                        {
                            ProductId = item.ProductId,
                            Quantity = item.Quantity,
                            Price = item.Price
                        });
                    }

                    _context.Orders.Add(order);
                    await _context.SaveChangesAsync();

                    Console.WriteLine($"✅ Order #{order.Id} đã lưu thành công");

                    // Xóa giỏ hàng
                    cart.Items.RemoveAll(i => i.IsSelected);
                    if (cart.Items.Any())
                        HttpContext.Session.SetObjectAsJson("Cart", cart);
                    else
                        HttpContext.Session.Remove("Cart");

                    // Xóa session pending
                    HttpContext.Session.Remove(sessionKey);

                    return Json(new
                    {
                        isPaid = true,
                        orderId = order.Id,
                        message = "Thanh toán thành công!"
                    });
                }

                return Json(new { isPaid = false, message = "Chưa nhận được thanh toán" });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ CheckPaymentStatus Error: {ex.Message}");
                Console.WriteLine($"❌ Stack: {ex.StackTrace}");
                return Json(new { isPaid = false, message = $"Lỗi: {ex.Message}" });
            }
        }
        // Hủy đơn hàng
        [HttpPost]
        public IActionResult CancelOrder([FromBody] CancelOrderRequest request)
        {
            try
            {
                if (!string.IsNullOrEmpty(request.SessionKey))
                {
                    HttpContext.Session.Remove(request.SessionKey);
                    Console.WriteLine($"✅ Đã hủy session: {request.SessionKey}");
                }
                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ CancelOrder: {ex.Message}");
                return Json(new { success = false });
            }
        }

        // Trang đặt hàng thành công
        public async Task<IActionResult> OrderCompleted(int orderId)
        {
            var order = await _context.Orders
                .Include(o => o.OrderDetails)
                .ThenInclude(od => od.Product)
                .FirstOrDefaultAsync(o => o.Id == orderId);

            if (order == null)
            {
                return NotFound();
            }

            return View("OrderCompleted", order); // truyền toàn bộ object Order

        }

        // ========== CÁC HÀM HỖ TRỢ KHÁC ==========

        private Product GetProductFromDatabase(int productId)
        {
            return _context.Products
                .Include(p => p.Category)
                .FirstOrDefault(p => p.Id == productId);
        }

        [HttpGet]
        public IActionResult GetCartItemCount()
        {
            int itemCount = 0;
            var cart = HttpContext.Session.GetObjectFromJson<ShoppingCart>("Cart");
            if (cart != null)
            {
                itemCount = cart.Items.Sum(item => item.Quantity);
            }
            return Json(new { cartItemCount = itemCount });
        }

        [HttpPost]
        public IActionResult UpdateCartItemQuantity(int productId, int quantity)
        {
            var cart = HttpContext.Session.GetObjectFromJson<ShoppingCart>("Cart");
            if (cart != null)
            {
                var item = cart.Items.FirstOrDefault(i => i.ProductId == productId);
                if (item != null)
                {
                    item.Quantity = quantity;
                    HttpContext.Session.SetObjectAsJson("Cart", cart);
                }
            }

            int cartItemCount = cart?.Items.Sum(item => item.Quantity) ?? 0;
            return Json(new { success = true, cartItemCount = cartItemCount });
        }

        public IActionResult Reorder(int orderId)
        {
            var order = _context.Orders
                .Include(o => o.OrderDetails)
                .ThenInclude(od => od.Product)
                .FirstOrDefault(o => o.Id == orderId);

            if (order == null)
            {
                return NotFound();
            }

            var cart = HttpContext.Session.GetObjectFromJson<ShoppingCart>("Cart") ?? new ShoppingCart();

            foreach (var detail in order.OrderDetails)
            {
                var existingItem = cart.Items.FirstOrDefault(i => i.ProductId == detail.ProductId);
                if (existingItem != null)
                {
                    existingItem.Quantity += detail.Quantity;
                }
                else
                {
                    cart.Items.Add(new CartItem
                    {
                        ProductId = detail.ProductId,
                        Name = detail.Product.Name,
                        Price = detail.Price,
                        Quantity = detail.Quantity
                    });
                }
            }

            HttpContext.Session.SetObjectAsJson("Cart", cart);
            return RedirectToAction("Index", "ShoppingCart");
        }

        [HttpPost]
        public IActionResult UpdateCart(int[] selectedItems, int[] quantities)
        {
            var cart = HttpContext.Session.GetObjectFromJson<ShoppingCart>("Cart");
            if (cart != null)
            {
                // Cập nhật số lượng
                for (int i = 0; i < cart.Items.Count; i++)
                {
                    if (i < quantities.Length)
                    {
                        cart.Items[i].Quantity = quantities[i];
                    }
                }

                // Cập nhật trạng thái chọn
                foreach (var item in cart.Items)
                {
                    item.IsSelected = selectedItems != null && selectedItems.Contains(item.ProductId);
                }

                HttpContext.Session.SetObjectAsJson("Cart", cart);
            }

            return RedirectToAction("Index");
        }

        [HttpPost]
        public IActionResult UpdateSelection(int productId, bool isSelected)
        {
            var cart = HttpContext.Session.GetObjectFromJson<ShoppingCart>("Cart");
            if (cart != null)
            {
                var item = cart.Items.FirstOrDefault(i => i.ProductId == productId);
                if (item != null)
                {
                    item.IsSelected = isSelected;
                    HttpContext.Session.SetObjectAsJson("Cart", cart);

                    decimal selectedTotal = cart.Items
                        .Where(i => i.IsSelected)
                        .Sum(i => i.Price * i.Quantity);

                    return Json(new
                    {
                        success = true,
                        selectedTotal = selectedTotal,
                        formattedTotal = selectedTotal.ToString("N0")
                    });
                }
            }

            return Json(new { success = false });
        }

        [HttpPost]
        public IActionResult UpdateAllSelection(bool selectAll)
        {
            var cart = HttpContext.Session.GetObjectFromJson<ShoppingCart>("Cart");
            if (cart != null)
            {
                foreach (var item in cart.Items)
                {
                    item.IsSelected = selectAll;
                }
                HttpContext.Session.SetObjectAsJson("Cart", cart);

                decimal selectedTotal = selectAll
                    ? cart.Items.Sum(i => i.Price * i.Quantity)
                    : 0;

                return Json(new
                {
                    success = true,
                    selectedTotal = selectedTotal,
                    formattedTotal = selectedTotal.ToString("N0")
                });
            }

            return Json(new { success = false });
        }
        public class CancelOrderRequest
        {
            public string SessionKey { get; set; }
        }
        // Thêm action này vào ShoppingCartController

        // Xác nhận thanh toán thủ công từ khách hàng
        // Thêm action này vào ShoppingCartController

        // Xác nhận thanh toán thủ công từ khách hàng
        //[HttpPost]
        //public async Task<IActionResult> ConfirmManualPayment([FromBody] CancelOrderRequest request)
        //{
        //    try
        //    {
        //        Console.WriteLine($"💳 Xác nhận thủ công: {request.SessionKey}");

        //        // Lấy dữ liệu từ session dưới dạng JSON string
        //        var sessionJson = HttpContext.Session.GetString(request.SessionKey);
        //        if (string.IsNullOrEmpty(sessionJson))
        //        {
        //            return Json(new { success = false, message = "Session hết hạn" });
        //        }

        //        // Deserialize thành Dictionary
        //        var pendingData = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(sessionJson);
        //        if (pendingData == null)
        //        {
        //            return Json(new { success = false, message = "Dữ liệu không hợp lệ" });
        //        }

        //        var cart = HttpContext.Session.GetObjectFromJson<ShoppingCart>("Cart");
        //        if (cart == null)
        //            return Json(new { success = false, message = "Giỏ hàng hết hạn" });

        //        // Tạo đơn hàng với trạng thái "Chờ xác nhận thanh toán"
        //        var order = new Order
        //        {
        //            UserId = pendingData["UserId"].GetString(),
        //            CustomerFullName = pendingData["CustomerFullName"].GetString(),
        //            PhoneNumber = pendingData["PhoneNumber"].GetString(),
        //            Email = pendingData["Email"].GetString(),
        //            ShippingAddress = pendingData["ShippingAddress"].GetString(),
        //            PaymentMethod = pendingData["PaymentMethod"].GetString(),
        //            Notes = pendingData.ContainsKey("Notes") ? pendingData["Notes"].GetString() ?? "" : "",
        //            DiscountCode = pendingData.ContainsKey("DiscountCode") ? pendingData["DiscountCode"].GetString() ?? "" : "",
        //            OrderDate = DateTime.UtcNow,
        //            TotalBeforeDiscount = pendingData["TotalBeforeDiscount"].GetDecimal(),
        //            TotalDiscountAmount = pendingData["TotalDiscountAmount"].GetDecimal(),
        //            FinalTotal = pendingData["FinalTotal"].GetDecimal(),
        //            TotalPrice = pendingData["FinalTotal"].GetDecimal(),
        //            PaymentStatus = "Pending", // Chờ admin xác nhận
        //            Status = "Chờ xác nhận"
        //        };

        //        order.OrderDetails = new List<OrderDetail>();
        //        var orderItems = pendingData["OrderItems"].EnumerateArray();
        //        foreach (var item in orderItems)
        //        {
        //            order.OrderDetails.Add(new OrderDetail
        //            {
        //                ProductId = item.GetProperty("ProductId").GetInt32(),
        //                Quantity = item.GetProperty("Quantity").GetInt32(),
        //                Price = item.GetProperty("Price").GetDecimal()
        //            });
        //        }

        //        _context.Orders.Add(order);
        //        await _context.SaveChangesAsync();

        //        Console.WriteLine($"✅ Order #{order.Id} đã tạo - Chờ xác nhận thanh toán");

        //        // Xóa giỏ hàng
        //        cart.Items.RemoveAll(i => i.IsSelected);
        //        if (cart.Items.Any())
        //            HttpContext.Session.SetObjectAsJson("Cart", cart);
        //        else
        //            HttpContext.Session.Remove("Cart");

        //        // Xóa session
        //        HttpContext.Session.Remove(request.SessionKey);

        //        return Json(new { success = true, orderId = order.Id, message = "Đơn hàng đã được tạo, đang chờ xác nhận thanh toán!" });
        //    }
        //    catch (Exception ex)
        //    {
        //        Console.WriteLine($"❌ ConfirmManualPayment: {ex.Message}\n{ex.StackTrace}");
        //        return Json(new { success = false, message = $"Lỗi: {ex.Message}" });
        //    }
        //}
        [HttpPost]
        public async Task<IActionResult> ConfirmManualPayment([FromBody] CancelOrderRequest request)
        {
            try
            {
                Console.WriteLine($"💳 Xác nhận thủ công: {request.SessionKey}");

                // ✅ SỬA: Deserialize thành class cụ thể
                var pendingData = HttpContext.Session.GetObjectFromJson<PendingOrderData>(request.SessionKey);

                if (pendingData == null)
                {
                    return Json(new { success = false, message = "Session hết hạn" });
                }

                var cart = HttpContext.Session.GetObjectFromJson<ShoppingCart>("Cart");
                if (cart == null)
                    return Json(new { success = false, message = "Giỏ hàng hết hạn" });

                // Tạo đơn hàng với trạng thái "Chờ xác nhận thanh toán"
                var order = new Order
                {
                    UserId = pendingData.UserId,
                    CustomerFullName = pendingData.CustomerFullName,
                    PhoneNumber = pendingData.PhoneNumber,
                    Email = pendingData.Email,
                    ShippingAddress = pendingData.ShippingAddress,
                    PaymentMethod = pendingData.PaymentMethod,
                    Notes = pendingData.Notes,
                    DiscountCode = pendingData.DiscountCode,
                    OrderDate = DateTime.UtcNow,
                    TotalBeforeDiscount = pendingData.TotalBeforeDiscount,
                    TotalDiscountAmount = pendingData.TotalDiscountAmount,
                    FinalTotal = pendingData.FinalTotal,
                    TotalPrice = pendingData.FinalTotal,
                    PaymentStatus = "Pending", // Chờ admin xác nhận
                    Status = "Chờ xác nhận"
                };

                order.OrderDetails = new List<OrderDetail>();
                foreach (var item in pendingData.OrderItems)
                {
                    order.OrderDetails.Add(new OrderDetail
                    {
                        ProductId = item.ProductId,
                        Quantity = item.Quantity,
                        Price = item.Price
                    });
                }

                _context.Orders.Add(order);
                await _context.SaveChangesAsync();

                Console.WriteLine($"✅ Order #{order.Id} đã tạo - Chờ xác nhận thanh toán");

                // Xóa giỏ hàng
                cart.Items.RemoveAll(i => i.IsSelected);
                if (cart.Items.Any())
                    HttpContext.Session.SetObjectAsJson("Cart", cart);
                else
                    HttpContext.Session.Remove("Cart");

                // Xóa session
                HttpContext.Session.Remove(request.SessionKey);

                return Json(new
                {
                    success = true,
                    orderId = order.Id,
                    message = "Đơn hàng đã được tạo, đang chờ xác nhận thanh toán!"
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ ConfirmManualPayment: {ex.Message}");
                Console.WriteLine($"❌ Stack: {ex.StackTrace}");
                return Json(new { success = false, message = $"Lỗi: {ex.Message}" });
            }
        }
        [HttpGet]
        public async Task<IActionResult> TestCassoAPI()
        {
            try
            {
                var apiKey = _configuration["Payment:Casso:ApiKey"];
                var fromDate = DateTime.Now.AddDays(-1).ToString("yyyy-MM-dd");
                var toDate = DateTime.Now.AddDays(1).ToString("yyyy-MM-dd");

                var url = $"https://oauth.casso.vn/v2/transactions?fromDate={fromDate}&toDate={toDate}&pageSize=20";

                using var client = new HttpClient();
                var request = new HttpRequestMessage(HttpMethod.Get, url);
                request.Headers.Add("Authorization", $"Apikey {apiKey}");

                var response = await client.SendAsync(request);
                var content = await response.Content.ReadAsStringAsync();

                return Content($@" <h3>Casso API Test</h3> <p>Status: {response.StatusCode}</p>  <pre>{content}</pre>  ", "text/html");
            }
            catch (Exception ex)
            {
                return Content($"Error: {ex.Message}", "text/html");
            }
        }
    }
}
public class CheckoutRequest
{
    public string CustomerFullName { get; set; }
    public string PhoneNumber { get; set; }
    public string Email { get; set; }
    public string ShippingAddress { get; set; }
    public string PaymentMethod { get; set; }
    public string Notes { get; set; }
    public string DiscountCode { get; set; }
    public bool SaveNewAddress { get; set; }
    public string ShippingAddressId { get; set; }
}