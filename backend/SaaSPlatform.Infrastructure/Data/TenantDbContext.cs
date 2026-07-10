using Microsoft.EntityFrameworkCore;
using SaaSPlatform.Core.Entities;
using SaaSPlatform.Core.Interfaces;

namespace SaaSPlatform.Infrastructure.Data
{
    public class TenantDbContext : DbContext
    {
        private readonly ITenantProvider _tenantProvider;

        public TenantDbContext(DbContextOptions<TenantDbContext> options, ITenantProvider tenantProvider)
            : base(options)
        {
            _tenantProvider = tenantProvider;
        }

        public DbSet<Tenant> Tenants { get; set; } = null!;
        public DbSet<Warehouse> Warehouses { get; set; } = null!;
        public DbSet<Product> Products { get; set; } = null!;
        public DbSet<TaxConfiguration> TaxConfigurations { get; set; } = null!;
        public DbSet<StockTransfer> StockTransfers { get; set; } = null!;
        public DbSet<Vendor> Vendors { get; set; } = null!;
        public DbSet<VendorDeposit> VendorDeposits { get; set; } = null!;
        public DbSet<PurchaseOrder> PurchaseOrders { get; set; } = null!;
        public DbSet<PurchaseOrderItem> PurchaseOrderItems { get; set; } = null!;
        public DbSet<GoodsReceipt> GoodsReceipts { get; set; } = null!;
        public DbSet<GoodsReceiptItem> GoodsReceiptItems { get; set; } = null!;
        public DbSet<Invoice> Invoices { get; set; } = null!;
        public DbSet<InvoiceItem> InvoiceItems { get; set; } = null!;
        public DbSet<Account> Accounts { get; set; } = null!;
        public DbSet<Voucher> Vouchers { get; set; } = null!;
        public DbSet<VoucherLine> VoucherLines { get; set; } = null!;

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (!optionsBuilder.IsConfigured)
            {
                string tenantId = _tenantProvider.GetTenantId();
                if (string.IsNullOrWhiteSpace(tenantId)) tenantId = "default";
                optionsBuilder.UseSqlite($"Data Source=tenant_{tenantId}.db");
            }
            base.OnConfiguring(optionsBuilder);
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.Entity<Warehouse>().HasKey(w => w.Id);
            modelBuilder.Entity<Product>().HasKey(p => p.Id);
            modelBuilder.Entity<TaxConfiguration>().HasKey(t => t.Id);

            modelBuilder.Entity<StockTransfer>()
                .HasOne(st => st.FromWarehouse).WithMany().HasForeignKey(st => st.FromWarehouseId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<StockTransfer>()
                .HasOne(st => st.ToWarehouse).WithMany().HasForeignKey(st => st.ToWarehouseId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<StockTransfer>()
                .HasOne(st => st.Product).WithMany().HasForeignKey(st => st.ProductId).OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Vendor>().HasKey(v => v.Id);
            modelBuilder.Entity<VendorDeposit>()
                .HasOne(vd => vd.Vendor).WithMany(v => v.Deposits).HasForeignKey(vd => vd.VendorId).OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<PurchaseOrder>().HasOne(po => po.Vendor).WithMany().HasForeignKey(po => po.VendorId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<PurchaseOrderItem>().HasOne(poi => poi.PurchaseOrder).WithMany(po => po.Items).HasForeignKey(poi => poi.PurchaseOrderId).OnDelete(DeleteBehavior.Cascade);
            modelBuilder.Entity<PurchaseOrderItem>().HasOne(poi => poi.Product).WithMany().HasForeignKey(poi => poi.ProductId).OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<GoodsReceipt>().HasOne(gr => gr.Vendor).WithMany().HasForeignKey(gr => gr.VendorId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<GoodsReceipt>().HasOne(gr => gr.Warehouse).WithMany().HasForeignKey(gr => gr.WarehouseId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<GoodsReceiptItem>().HasOne(gri => gri.GoodsReceipt).WithMany(gr => gr.Items).HasForeignKey(gri => gri.GoodsReceiptId).OnDelete(DeleteBehavior.Cascade);
            modelBuilder.Entity<GoodsReceiptItem>().HasOne(gri => gri.Product).WithMany().HasForeignKey(gri => gri.ProductId).OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<InvoiceItem>().HasOne(ii => ii.Invoice).WithMany(i => i.Items).HasForeignKey(ii => ii.InvoiceId).OnDelete(DeleteBehavior.Cascade);
            modelBuilder.Entity<InvoiceItem>().HasOne(ii => ii.Product).WithMany().HasForeignKey(ii => ii.ProductId).OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<VoucherLine>().HasOne(vl => vl.Voucher).WithMany(v => v.Lines).HasForeignKey(vl => vl.VoucherId).OnDelete(DeleteBehavior.Cascade);
            modelBuilder.Entity<VoucherLine>().HasOne(vl => vl.Account).WithMany().HasForeignKey(vl => vl.AccountId).OnDelete(DeleteBehavior.Restrict);
        }
    }
}