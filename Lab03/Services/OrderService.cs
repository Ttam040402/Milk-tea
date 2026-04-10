//using Lab03.Data;
//using Lab03.Models;
//using Microsoft.EntityFrameworkCore;

//namespace Lab03.Services
//{
//    public class OrderService
//    {
//        private readonly ApplicationDbContext _context;

//        public OrderService(ApplicationDbContext context)
//        {
//            _context = context;
//        }

//        public async Task<Order> CreateOrderWithDiscount(string userId, List<CartItem> cartItems, string discountCode)
//        {
//            // Kiểm tra và lấy thông tin giảm giá
//            var discount = await _context.Discounts
//                .Where(d => d.Code == discountCode && d.IsActive)
//                .FirstOrDefaultAsync();

//            // Validate discount
//            if (discount != null)
//            {
//                if (DateTime.Now < discount.StartDate || DateTime.Now > discount.EndDate)
//                {
//                    discount = null; // Mã không còn hiệu lực
//                }
//                else if (discount.UsageLimit > 0 && discount.UsageCount >= discount.UsageLimit)
//                {
//                    discount = null; // Đã hết lượt sử dụng
//                }
//            }

//            // Tạo đơn hàng
//            var order = new Order
//            {
//                UserId = userId,
//                OrderDate = DateTime.Now,
//                Status = "Pending"
//            };

//            // Tính toán chi tiết đơn hàng
//            decimal totalBeforeDiscount = 0;
//            decimal totalDiscountAmount = 0;
//            var orderDetails = new List<OrderDetail>();

//            foreach (var item in cartItems)
//            {
//                var product = await _context.Products.FindAsync(item.ProductId);
//                decimal itemTotal = product.Price * item.Quantity;
//                totalBeforeDiscount += itemTotal;

//                decimal itemDiscountAmount = 0;

//                if (discount != null && totalBeforeDiscount >= discount.MinimumOrderValue)
//                {
//                    if (discount.Type == DiscountType.Percentage)
//                    {
//                        itemDiscountAmount = itemTotal * discount.Value / 100;
//                    }
//                    else if (discount.Type == DiscountType.FixedAmount)
//                    {
//                        // Tính tỷ lệ phần trăm giá trị mặt hàng so với tổng đơn hàng
//                        decimal proportion = itemTotal / totalBeforeDiscount;
//                        itemDiscountAmount = discount.Value * proportion;
//                    }

//                    // Kiểm tra giới hạn tối đa
//                    if (discount.MaximumDiscountAmount > 0 &&
//                        itemDiscountAmount > discount.MaximumDiscountAmount)
//                    {
//                        itemDiscountAmount = discount.MaximumDiscountAmount;
//                    }
//                }

//                totalDiscountAmount += itemDiscountAmount;

//                orderDetails.Add(new OrderDetail
//                {
//                    ProductId = product.Id,
//                    Price = product.Price,
//                    Quantity = item.Quantity,
//                    DiscountId = discount?.Id,
//                    DiscountAmount = itemDiscountAmount,
//                    PriceAfterDiscount = itemTotal - itemDiscountAmount
//                });
//            }

//            // Cập nhật tổng đơn hàng
//            order.TotalBeforeDiscount = totalBeforeDiscount;
//            order.TotalDiscountAmount = totalDiscountAmount;
//            order.FinalTotal = totalBeforeDiscount - totalDiscountAmount;

//            // Lưu đơn hàng
//            _context.Orders.Add(order);
//            await _context.SaveChangesAsync();

//            // Lưu chi tiết đơn hàng
//            foreach (var detail in orderDetails)
//            {
//                detail.OrderId = order.Id;
//                _context.OrderDetails.Add(detail);
//            }
//            await _context.SaveChangesAsync();

//            // Cập nhật số lần sử dụng mã giảm giá
//            if (discount != null)
//            {
//                discount.UsageCount++;
//                await _context.SaveChangesAsync();
//            }

//            return order;
//        }

//        public async Task<bool> ApplyDiscountToOrder(int orderId, string discountCode)
//        {
//            var order = await _context.Orders
//                .Include(o => o.OrderDetails)
//                .FirstOrDefaultAsync(o => o.Id == orderId);

//            if (order == null) return false;

//            var discount = await _context.Discounts
//                .Where(d => d.Code == discountCode && d.IsActive)
//                .FirstOrDefaultAsync();

//            if (discount == null) return false;

//            // Validate discount
//            if (DateTime.Now < discount.StartDate || DateTime.Now > discount.EndDate ||
//                (discount.UsageLimit > 0 && discount.UsageCount >= discount.UsageLimit) ||
//                order.TotalBeforeDiscount < discount.MinimumOrderValue)
//            {
//                return false;
//            }

//            decimal totalDiscountAmount = 0;

//            foreach (var detail in order.OrderDetails)
//            {
//                decimal itemTotal = detail.Price * detail.Quantity;
//                decimal itemDiscountAmount = 0;

//                if (discount.Type == DiscountType.Percentage)
//                {
//                    itemDiscountAmount = itemTotal * discount.Value / 100;
//                }
//                else if (discount.Type == DiscountType.FixedAmount)
//                {
//                    decimal proportion = itemTotal / order.TotalBeforeDiscount;
//                    itemDiscountAmount = discount.Value * proportion;
//                }

//                // Kiểm tra giới hạn tối đa
//                if (discount.MaximumDiscountAmount > 0 &&
//                    itemDiscountAmount > discount.MaximumDiscountAmount)
//                {
//                    itemDiscountAmount = discount.MaximumDiscountAmount;
//                }

//                totalDiscountAmount += itemDiscountAmount;

//                detail.DiscountId = discount.Id;
//                detail.DiscountAmount = itemDiscountAmount;
//                detail.PriceAfterDiscount = itemTotal - itemDiscountAmount;
//            }

//            // Cập nhật tổng đơn hàng
//            order.TotalDiscountAmount = totalDiscountAmount;
//            order.FinalTotal = order.TotalBeforeDiscount - totalDiscountAmount;

//            // Cập nhật số lần sử dụng
//            discount.UsageCount++;
//            await _context.SaveChangesAsync();

//            return true;
//        }
//    }
//}

//{
    using Lab03.Data;
    using Lab03.Models;
    using Microsoft.EntityFrameworkCore;

    namespace Lab03.Services
    {
        public class OrderService
        {
            private readonly ApplicationDbContext _context;

            public OrderService(ApplicationDbContext context)
            {
                _context = context;
            }

            public async Task<Order> CreateOrderWithDiscount(string userId, List<CartItem> cartItems, string discountCode,
                string customerName, string phoneNumber, string email, string paymentMethod)
            {
                // Validate input
                if (string.IsNullOrEmpty(userId)) throw new ArgumentNullException(nameof(userId));
                if (cartItems == null || !cartItems.Any())
                    throw new ArgumentException("Cart cannot be empty", nameof(cartItems));

                // Process discount
                var (discount, userDiscount) = await ProcessDiscount(userId, discountCode);

                // Create and save order
                var order = await CreateAndSaveOrder(
                    userId, cartItems, discount,
                    customerName, phoneNumber, email, paymentMethod);

                // Update discount usage if applicable
                await UpdateDiscountUsage(discount, userDiscount, order.Id);

                return order;
            }

            private async Task<(Discount discount, UserDiscount userDiscount)> ProcessDiscount(string userId, string discountCode)
            {
                if (string.IsNullOrEmpty(discountCode))
                    return (null, null);

                var discount = await _context.Discounts
                    .FirstOrDefaultAsync(d => d.Code == discountCode && d.IsActive);

                if (discount == null)
                    throw new Exception("Mã giảm giá không tồn tại");

                ValidateDiscount(discount);

                var userDiscount = await _context.UserDiscounts
                    .FirstOrDefaultAsync(ud => ud.UserId == userId &&
                                            ud.DiscountId == discount.Id &&
                                            !ud.IsUsed);

                if (userDiscount == null)
                    throw new Exception("Bạn không có quyền sử dụng mã giảm giá này");

                return (discount, userDiscount);
            }

            private void ValidateDiscount(Discount discount)
            {
                if (DateTime.Now < discount.StartDate || DateTime.Now > discount.EndDate)
                    throw new Exception("Mã giảm giá không trong thời gian hiệu lực");

                if (discount.UsageLimit > 0 && discount.UsageCount >= discount.UsageLimit)
                    throw new Exception("Mã giảm giá đã hết lượt sử dụng");
            }

            private async Task<Order> CreateAndSaveOrder(
                string userId, List<CartItem> cartItems, Discount discount,
                string customerName, string phoneNumber, string email, string paymentMethod)
            {
                var (order, orderDetails) = await CreateOrder(
                    userId, cartItems, discount,
                    customerName, phoneNumber, email, paymentMethod);

                await SaveOrderWithDetails(order, orderDetails);

                return order;
            }

            private async Task<(Order order, List<OrderDetail> orderDetails)> CreateOrder(
                string userId, List<CartItem> cartItems, Discount discount,
                string customerName, string phoneNumber, string email, string paymentMethod)
            {
                var order = new Order
                {
                    UserId = userId,
                    OrderDate = DateTime.Now,
                    Status = "Pending",
                    CustomerFullName = customerName,
                    PhoneNumber = phoneNumber,
                    Email = email,
                    PaymentMethod = paymentMethod,
                    DiscountId = discount?.Id
                };

                var (totalBeforeDiscount, totalDiscountAmount, orderDetails) =
                    await CalculateOrderDetails(cartItems, discount);

                order.TotalBeforeDiscount = totalBeforeDiscount;
                order.TotalDiscountAmount = totalDiscountAmount;
                order.FinalTotal = totalBeforeDiscount - totalDiscountAmount;

                return (order, orderDetails);
            }

            private async Task UpdateDiscountUsage(Discount discount, UserDiscount userDiscount, int orderId)
            {
                if (discount == null || userDiscount == null) return;

                using (var transaction = await _context.Database.BeginTransactionAsync())
                {
                    try
                    {
                        discount.UsageCount++;
                        userDiscount.IsUsed = true;
                        userDiscount.UsedDate = DateTime.Now;
                        userDiscount.OrderId = orderId;

                        await _context.SaveChangesAsync();
                        await transaction.CommitAsync();
                    }
                    catch
                    {
                        await transaction.RollbackAsync();
                        throw;
                    }
                }
            }

            private async Task<(decimal, decimal, List<OrderDetail>)> CalculateOrderDetails(
                List<CartItem> cartItems, Discount discount)
            {
                decimal totalBeforeDiscount = 0;
                decimal totalDiscountAmount = 0;
                var orderDetails = new List<OrderDetail>();

                foreach (var item in cartItems)
                {
                    var product = await _context.Products.FindAsync(item.ProductId);
                    if (product == null)
                        throw new ArgumentException($"Sản phẩm ID {item.ProductId} không tồn tại");

                    var (itemTotal, itemDiscountAmount) = CalculateItemValues(item, product, discount, totalBeforeDiscount);

                    totalBeforeDiscount += itemTotal;
                    totalDiscountAmount += itemDiscountAmount;

                    orderDetails.Add(new OrderDetail
                    {
                        ProductId = product.Id,
                        Price = product.Price,
                        Quantity = item.Quantity,
                        DiscountId = discount?.Id,
                        DiscountAmount = itemDiscountAmount,
                        PriceAfterDiscount = itemTotal - itemDiscountAmount
                    });
                }

                return (totalBeforeDiscount, totalDiscountAmount, orderDetails);
            }

            private (decimal itemTotal, decimal itemDiscountAmount) CalculateItemValues(
                CartItem item, Product product, Discount discount, decimal currentOrderTotal)
            {
                decimal itemTotal = product.Price * item.Quantity;
                decimal itemDiscountAmount = 0;

                if (discount != null && (currentOrderTotal + itemTotal) >= discount.MinimumOrderValue)
                {
                    itemDiscountAmount = CalculateDiscountAmount(itemTotal, currentOrderTotal + itemTotal, discount);
                }

                return (itemTotal, itemDiscountAmount);
            }

            private decimal CalculateDiscountAmount(decimal itemTotal, decimal orderTotal, Discount discount)
            {
                decimal discountAmount = discount.Type == DiscountType.Percentage
                    ? itemTotal * discount.Value / 100
                    : discount.Value * (itemTotal / orderTotal);

                return discount.MaximumDiscountAmount > 0
                    ? Math.Min(discountAmount, discount.MaximumDiscountAmount)
                    : discountAmount;
            }

            private async Task SaveOrderWithDetails(Order order, List<OrderDetail> orderDetails)
            {
                using (var transaction = await _context.Database.BeginTransactionAsync())
                {
                    try
                    {
                        _context.Orders.Add(order);
                        await _context.SaveChangesAsync();

                        foreach (var detail in orderDetails)
                        {
                            detail.OrderId = order.Id;
                            _context.OrderDetails.Add(detail);
                        }

                        await _context.SaveChangesAsync();
                        await transaction.CommitAsync();
                    }
                    catch
                    {
                        await transaction.RollbackAsync();
                        throw;
                    }
                }
            }
        public async Task<bool> ApplyDiscountToOrder(int orderId, string discountCode, string userId)
        {
            var order = await _context.Orders
                .Include(o => o.OrderDetails)
                .FirstOrDefaultAsync(o => o.Id == orderId);

            if (order == null || order.UserId != userId)
                return false;

            var (discount, userDiscount) = await ProcessDiscount(userId, discountCode);
            if (discount == null)
                return false;

            // Kiểm tra điều kiện áp dụng
            if (order.TotalBeforeDiscount < discount.MinimumOrderValue)
                return false;

            // Tính toán lại discount
            decimal totalDiscountAmount = 0;
            foreach (var detail in order.OrderDetails)
            {
                decimal itemTotal = detail.Price * detail.Quantity;
                decimal itemDiscountAmount = CalculateDiscountAmount(
                    itemTotal,
                    order.TotalBeforeDiscount,
                    discount);

                totalDiscountAmount += itemDiscountAmount;
                detail.DiscountId = discount.Id;
                detail.DiscountAmount = itemDiscountAmount;
                detail.PriceAfterDiscount = itemTotal - itemDiscountAmount;
            }

            // Cập nhật đơn hàng
            order.DiscountId = discount.Id;
            order.TotalDiscountAmount = totalDiscountAmount;
            order.FinalTotal = order.TotalBeforeDiscount - totalDiscountAmount;

            // Ghi lại lịch sử dùng discount
            await UpdateDiscountUsage(discount, userDiscount, order.Id);

            return true;
        }
    }
    }