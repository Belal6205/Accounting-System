using Microsoft.EntityFrameworkCore;

namespace AccountingSystem.Models;

public class AppDbContext : DbContext
{
    private readonly TenantProvider _tenant;

    public AppDbContext(DbContextOptions<AppDbContext> options, TenantProvider tenant) : base(options)
    {
        _tenant = tenant;
    }

    public int TenantId => _tenant.TenantId;

    public DbSet<Company> Companies => Set<Company>();
    public DbSet<User> Users => Set<User>();
    public DbSet<UserPermission> UserPermissions => Set<UserPermission>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<Treasury> Treasuries => Set<Treasury>();
    public DbSet<Transaction> Transactions => Set<Transaction>();
    public DbSet<Sale> Sales => Set<Sale>();
    public DbSet<SaleItem> SaleItems => Set<SaleItem>();
    public DbSet<Purchase> Purchases => Set<Purchase>();
    public DbSet<PurchaseItem> PurchaseItems => Set<PurchaseItem>();
    public DbSet<SaleReturn> SaleReturns => Set<SaleReturn>();
    public DbSet<SaleReturnItem> SaleReturnItems => Set<SaleReturnItem>();
    public DbSet<PurchaseReturn> PurchaseReturns => Set<PurchaseReturn>();
    public DbSet<PurchaseReturnItem> PurchaseReturnItems => Set<PurchaseReturnItem>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<BackupSetting> BackupSettings => Set<BackupSetting>();

    // Advanced features
    public DbSet<Currency> Currencies => Set<Currency>();
    public DbSet<CostCenter> CostCenters => Set<CostCenter>();
    public DbSet<Warehouse> Warehouses => Set<Warehouse>();
    public DbSet<WarehouseStock> WarehouseStocks => Set<WarehouseStock>();
    public DbSet<StockMovement> StockMovements => Set<StockMovement>();
    public DbSet<Check> Checks => Set<Check>();
    public DbSet<Installment> Installments => Set<Installment>();
    public DbSet<InstallmentPayment> InstallmentPayments => Set<InstallmentPayment>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<EmailSetting> EmailSettings => Set<EmailSetting>();

    // Purchase Orders / Sales Quotations
    public DbSet<PurchaseOrder> PurchaseOrders => Set<PurchaseOrder>();
    public DbSet<PurchaseOrderItem> PurchaseOrderItems => Set<PurchaseOrderItem>();
    public DbSet<SalesQuotation> SalesQuotations => Set<SalesQuotation>();
    public DbSet<SalesQuotationItem> SalesQuotationItems => Set<SalesQuotationItem>();
    public DbSet<CostMethodSetting> CostMethodSettings => Set<CostMethodSetting>();

    // Professional features
    public DbSet<Expense> Expenses => Set<Expense>();
    public DbSet<PaymentRecord> PaymentRecords => Set<PaymentRecord>();
    public DbSet<MonthlyBudget> MonthlyBudgets => Set<MonthlyBudget>();

    // AI Predictions
    public DbSet<AiPrediction> AiPredictions => Set<AiPrediction>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>().HasIndex(u => u.Email).IsUnique();
        modelBuilder.Entity<Product>().HasIndex(p => p.Barcode).IsUnique();

        // ===== GLOBAL QUERY FILTERS for multi-tenant isolation =====
        modelBuilder.Entity<Currency>().HasQueryFilter(e => e.CompanyId == _tenant.TenantId);
        modelBuilder.Entity<CostCenter>().HasQueryFilter(e => e.CompanyId == _tenant.TenantId);
        modelBuilder.Entity<Warehouse>().HasQueryFilter(e => e.CompanyId == _tenant.TenantId);
        modelBuilder.Entity<StockMovement>().HasQueryFilter(e => e.CompanyId == _tenant.TenantId);
        modelBuilder.Entity<Check>().HasQueryFilter(e => e.CompanyId == _tenant.TenantId);
        modelBuilder.Entity<Installment>().HasQueryFilter(e => e.CompanyId == _tenant.TenantId);
        modelBuilder.Entity<InstallmentPayment>().HasQueryFilter(e => e.CompanyId == _tenant.TenantId);
        modelBuilder.Entity<Notification>().HasQueryFilter(e => e.CompanyId == _tenant.TenantId);
        modelBuilder.Entity<EmailSetting>().HasQueryFilter(e => e.CompanyId == _tenant.TenantId);
        modelBuilder.Entity<User>().HasQueryFilter(e => e.CompanyId == _tenant.TenantId);
        modelBuilder.Entity<UserPermission>().HasQueryFilter(e => e.CompanyId == _tenant.TenantId);
        modelBuilder.Entity<Category>().HasQueryFilter(e => e.CompanyId == _tenant.TenantId);
        modelBuilder.Entity<Product>().HasQueryFilter(e => e.CompanyId == _tenant.TenantId);
        modelBuilder.Entity<Customer>().HasQueryFilter(e => e.CompanyId == _tenant.TenantId);
        modelBuilder.Entity<Supplier>().HasQueryFilter(e => e.CompanyId == _tenant.TenantId);
        modelBuilder.Entity<Treasury>().HasQueryFilter(e => e.CompanyId == _tenant.TenantId);
        modelBuilder.Entity<Transaction>().HasQueryFilter(e => e.CompanyId == _tenant.TenantId);
        modelBuilder.Entity<Sale>().HasQueryFilter(e => e.CompanyId == _tenant.TenantId);
        modelBuilder.Entity<SaleItem>().HasQueryFilter(e => e.CompanyId == _tenant.TenantId);
        modelBuilder.Entity<Purchase>().HasQueryFilter(e => e.CompanyId == _tenant.TenantId);
        modelBuilder.Entity<PurchaseItem>().HasQueryFilter(e => e.CompanyId == _tenant.TenantId);
        modelBuilder.Entity<SaleReturn>().HasQueryFilter(e => e.CompanyId == _tenant.TenantId);
        modelBuilder.Entity<SaleReturnItem>().HasQueryFilter(e => e.CompanyId == _tenant.TenantId);
        modelBuilder.Entity<PurchaseReturn>().HasQueryFilter(e => e.CompanyId == _tenant.TenantId);
        modelBuilder.Entity<PurchaseReturnItem>().HasQueryFilter(e => e.CompanyId == _tenant.TenantId);
        modelBuilder.Entity<BackupSetting>().HasQueryFilter(e => e.CompanyId == _tenant.TenantId);
        modelBuilder.Entity<WarehouseStock>().HasQueryFilter(e => e.CompanyId == _tenant.TenantId);
        modelBuilder.Entity<Expense>().HasQueryFilter(e => e.CompanyId == _tenant.TenantId);
        modelBuilder.Entity<PaymentRecord>().HasQueryFilter(e => e.CompanyId == _tenant.TenantId);
        modelBuilder.Entity<PurchaseOrder>().HasQueryFilter(e => e.CompanyId == _tenant.TenantId);
        modelBuilder.Entity<PurchaseOrderItem>().HasQueryFilter(e => e.CompanyId == _tenant.TenantId);
        modelBuilder.Entity<SalesQuotation>().HasQueryFilter(e => e.CompanyId == _tenant.TenantId);
        modelBuilder.Entity<SalesQuotationItem>().HasQueryFilter(e => e.CompanyId == _tenant.TenantId);
        modelBuilder.Entity<CostMethodSetting>().HasQueryFilter(e => e.CompanyId == _tenant.TenantId);
        modelBuilder.Entity<MonthlyBudget>().HasQueryFilter(e => e.CompanyId == _tenant.TenantId);
        modelBuilder.Entity<AiPrediction>().HasQueryFilter(e => e.CompanyId == _tenant.TenantId);

        // ===== RELATIONSHIPS =====
        modelBuilder.Entity<UserPermission>()
            .HasOne(p => p.User)
            .WithOne(u => u.Permission)
            .HasForeignKey<UserPermission>(p => p.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Sale>()
            .HasOne(s => s.Customer)
            .WithMany(c => c.Sales)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<SaleItem>()
            .HasOne(si => si.Sale)
            .WithMany(s => s.Items)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<SaleItem>()
            .HasOne(si => si.Product)
            .WithMany(p => p.SaleItems)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<PurchaseItem>()
            .HasOne(pi => pi.Purchase)
            .WithMany(p => p.Items)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<PurchaseItem>()
            .HasOne(pi => pi.Product)
            .WithMany(p => p.PurchaseItems)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Product>()
            .HasOne(p => p.Category)
            .WithMany(c => c.Products)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Sale>()
            .HasOne(s => s.Currency).WithMany().OnDelete(DeleteBehavior.SetNull);
        modelBuilder.Entity<Sale>()
            .HasOne(s => s.CostCenter).WithMany().OnDelete(DeleteBehavior.SetNull);
        modelBuilder.Entity<Sale>()
            .HasOne(s => s.Warehouse).WithMany().OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<Purchase>()
            .HasOne(p => p.Currency).WithMany().OnDelete(DeleteBehavior.SetNull);
        modelBuilder.Entity<Purchase>()
            .HasOne(p => p.CostCenter).WithMany().OnDelete(DeleteBehavior.SetNull);
        modelBuilder.Entity<Purchase>()
            .HasOne(p => p.Warehouse).WithMany().OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<Product>()
            .HasOne(p => p.DefaultWarehouse).WithMany().OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<StockMovement>()
            .HasOne(m => m.Product).WithMany(p => p.StockMovements).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<StockMovement>()
            .HasOne(m => m.FromWarehouse).WithMany().OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<StockMovement>()
            .HasOne(m => m.ToWarehouse).WithMany().OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<WarehouseStock>()
            .HasOne(ws => ws.Product).WithMany(p => p.WarehouseStocks).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<WarehouseStock>()
            .HasOne(ws => ws.Warehouse).WithMany().OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<WarehouseStock>()
            .HasIndex(ws => new { ws.ProductId, ws.WarehouseId }).IsUnique();

        modelBuilder.Entity<Check>()
            .HasOne(c => c.Customer).WithMany().OnDelete(DeleteBehavior.SetNull);
        modelBuilder.Entity<Check>()
            .HasOne(c => c.Supplier).WithMany().OnDelete(DeleteBehavior.SetNull);
        modelBuilder.Entity<Check>()
            .HasOne(c => c.Sale).WithMany(s => s.Checks).OnDelete(DeleteBehavior.SetNull);
        modelBuilder.Entity<Check>()
            .HasOne(c => c.Purchase).WithMany(p => p.Checks).OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<Installment>()
            .HasOne(i => i.Sale).WithMany(s => s.Installments).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<InstallmentPayment>()
            .HasOne(p => p.Installment).WithMany(i => i.Payments).OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Notification>()
            .HasOne(n => n.User).WithMany().OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Expense>()
            .HasOne(e => e.CostCenter).WithMany().OnDelete(DeleteBehavior.SetNull);
        modelBuilder.Entity<Expense>()
            .HasOne(e => e.User).WithMany().OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<PaymentRecord>()
            .HasOne(p => p.Customer).WithMany().OnDelete(DeleteBehavior.SetNull);
        modelBuilder.Entity<PaymentRecord>()
            .HasOne(p => p.Supplier).WithMany().OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<PurchaseOrderItem>()
            .HasOne(pi => pi.PurchaseOrder).WithMany(po => po.Items).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<PurchaseOrderItem>()
            .HasOne(pi => pi.Product).WithMany().OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<PurchaseOrder>()
            .HasOne(po => po.ConvertedPurchase).WithMany().OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<SalesQuotationItem>()
            .HasOne(qi => qi.SalesQuotation).WithMany(q => q.Items).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<SalesQuotationItem>()
            .HasOne(qi => qi.Product).WithMany().OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<SalesQuotation>()
            .HasOne(q => q.ConvertedSale).WithMany().OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<MonthlyBudget>()
            .HasIndex(b => new { b.Year, b.Month }).IsUnique();
        modelBuilder.Entity<MonthlyBudget>()
            .HasOne(b => b.GeneratedBy).WithMany().OnDelete(DeleteBehavior.Restrict);

        // Company relationships
        foreach (var entity in modelBuilder.Model.GetEntityTypes()
            .Where(e => typeof(ICompanyScoped).IsAssignableFrom(e.ClrType)))
        {
            modelBuilder.Entity(entity.ClrType)
                .HasOne(typeof(Company), "Company")
                .WithMany()
                .HasForeignKey("CompanyId")
                .OnDelete(DeleteBehavior.Restrict);
        }
    }

    public override int SaveChanges()
    {
        ApplyAudit();
        return base.SaveChanges();
    }

    public override Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        ApplyAudit();
        return base.SaveChangesAsync(ct);
    }

    private void ApplyAudit()
    {
        var userId = _tenant.UserId;
        var companyId = _tenant.TenantId;
        var now = DateTime.UtcNow;

        foreach (var entry in ChangeTracker.Entries())
        {
            if (entry.State == EntityState.Added && entry.Entity is ICompanyScoped scoped)
            {
                if (companyId > 0)
                    scoped.CompanyId = companyId;
            }

            if (entry.Entity is IAuditable auditable)
            {
                if (entry.State == EntityState.Added)
                {
                    auditable.CreatedAt = now;
                    if (userId.HasValue)
                        auditable.CreatedById = userId.Value;
                }

                if (entry.State == EntityState.Modified)
                {
                    auditable.UpdatedAt = now;
                    if (userId.HasValue)
                        auditable.UpdatedById = userId.Value;
                }
            }
        }
    }
}
