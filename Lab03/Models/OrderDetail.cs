    namespace Lab03.Models
    {
        public class OrderDetail
        {
            public int Id { get; set; }
            public int OrderId { get; set; }
            public int ProductId { get; set; }
            public int Quantity { get; set; }
            public decimal Price { get; set; }
            public Order Order { get; set; }
            public Product Product { get; set; }

            public string? ImageUrl { get; set; }

            // Thêm các trường mới
            public int? DiscountId { get; set; } // Nullable vì không phải tất cả đơn hàng đều có mã giảm giá
            public decimal? DiscountAmount { get; set; } = 0m; // Số tiền được giảm
            public decimal PriceAfterDiscount { get; set; } // Giá sau khi giảm giá

            // Navigation properties
            public Discount Discount { get; set; }

        }
    }
