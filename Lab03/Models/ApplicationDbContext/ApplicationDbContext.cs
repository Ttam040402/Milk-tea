using Lab03.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using static NuGet.Packaging.PackagingConstants;

namespace Lab03.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

        public DbSet<Product> Products { get; set; }
        public DbSet<Category> Categories { get; set; }
        public DbSet<ProductImage> ProductImages { get; set; }
        public DbSet<Order> Orders { get; set; }
        public DbSet<OrderDetail> OrderDetails { get; set; }
        public DbSet<NhanVien> NhanViens { get; set; }
        public DbSet<Promotion> Promotions { get; set; }
        public DbSet<ContactMessage> ContactMessages { get; set; } // Thêm bảng phản hồi khách hàng
        public DbSet<Discount> Discounts { get; set; }
        public DbSet<UserDiscount> UserDiscounts { get; set; }

        public DbSet<ContactFormModel> ContactFormModels { get; set; }

        public DbSet<CustomerPoint> CustomerPoints { get; set; }

        public DbSet<OrderHistory> OrderHistories { get; set; }
        public DbSet<Expiration> Expirations { get; set; }
        public DbSet<Equipment> Equipments { get; set; }
        public DbSet<Supplier> Suppliers { get; set; }

        public DbSet<Notification> Notifications { get; set; }
        public DbSet<ProductSize> ProductSizes { get; set; }

        public DbSet<ShippingAddress> ShippingAddresses { get; set; }
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Thiết lập quan hệ giữa các bảng
            modelBuilder.Entity<UserDiscount>()
                .HasOne(ud => ud.User)
                .WithMany()
                .HasForeignKey(ud => ud.UserId);

            modelBuilder.Entity<UserDiscount>()
                .HasOne(ud => ud.Discount)
                .WithMany()
                .HasForeignKey(ud => ud.DiscountId);
            // Cấu hình quan hệ một-nhiều giữa Category và Product
            modelBuilder.Entity<Product>()
                .HasOne(p => p.Category)
                .WithMany(c => c.Products)
                .HasForeignKey(p => p.CategoryId);

            // Cấu hình quan hệ giữa OrderDetails và Discount
            modelBuilder.Entity<OrderDetail>()
                .HasOne(od => od.Discount)
                .WithMany()
                .HasForeignKey(od => od.DiscountId)
                .IsRequired(false); // Không bắt buộc phải có mã giảm giá

            // Cấu hình quan hệ giữa Order và Discount
            modelBuilder.Entity<Order>()
               .HasOne(o => o.Discount)
               .WithMany()
               .HasForeignKey(o => o.DiscountId)
               .OnDelete(DeleteBehavior.SetNull);

            // Cấu hình OrderHistory
            modelBuilder.Entity<OrderHistory>()
                .Property(h => h.ChangeDate)
                .HasDefaultValueSql("GETDATE()");
        }
    }
}