using BEShoe.Models;
using Microsoft.EntityFrameworkCore;
using System.Reflection;

namespace BEShoe.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
        {
        }

        // ================== CÁC BẢNG TRONG DATABASE (DbSets) ==================
        public DbSet<User> Users { get; set; }
        public DbSet<Brand> Brands { get; set; }
        public DbSet<Category> Categories { get; set; }
        public DbSet<Size> Sizes { get; set; }
        public DbSet<Variant> Variants { get; set; }
        public DbSet<Product> Products { get; set; }
        public DbSet<ProductDetail> ProductDetails { get; set; }
        public DbSet<ProductImage> ProductImages { get; set; }
        public DbSet<CartItem> CartItems { get; set; }
        public DbSet<Order> Orders { get; set; }
        public DbSet<OrderDetail> OrderDetails { get; set; }
        public DbSet<Carrier> Carriers { get; set; }
        public DbSet<Shipment> Shipments { get; set; }
        public DbSet<HistoryShipping> HistoryShippings { get; set; }
        public DbSet<DiscountEvent> DiscountEvents { get; set; }
        public DbSet<EventDetail> EventDetails { get; set; }
        public DbSet<ProductComment> ProductComments { get; set; }
        public DbSet<ChatSession> ChatSessions { get; set; }
        public DbSet<ChatMessage> ChatMessages { get; set; }
        public DbSet<Role> Roles { get; set; }
        public DbSet<Permission> Permissions { get; set; }
        public DbSet<RolePermission> RolePermissions { get; set; }
        public DbSet<VnpayCheckoutSession> VnpayCheckoutSessions { get; set; }
        public DbSet<VnpayRefundTransaction> VnpayRefundTransactions { get; set; }
        public DbSet<Voucher> Vouchers { get; set; }
        public DbSet<UserVoucher> UserVouchers { get; set; }
        public DbSet<VoucherUsage> VoucherUsages { get; set; }
        public DbSet<ReturnRequest> ReturnRequests { get; set; }
        public DbSet<ReturnRequestItem> ReturnRequestItems { get; set; }
        public DbSet<ReturnRequestImage> ReturnRequestImages { get; set; }
        public DbSet<WarrantyRequest> WarrantyRequests { get; set; }
        public DbSet<WarrantyRequestItem> WarrantyRequestItems { get; set; }
        public DbSet<WarrantyRequestImage> WarrantyRequestImages { get; set; }
        public DbSet<WarrantyPolicy> WarrantyPolicies { get; set; }
        public DbSet<ReturnPolicy> ReturnPolicies { get; set; }

        // ================== CẤU HÌNH RÀNG BUỘC (FLUENT API) ==================
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Clean Code: Lệnh này sẽ tự động quét toàn bộ project và áp dụng
            // tất cả các class có kế thừa IEntityTypeConfiguration<T> mà ta viết ở file khác.
            modelBuilder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());
        }
    }
}
