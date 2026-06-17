using Microsoft.EntityFrameworkCore;
using AccountingSystem.Models;

var builder = WebApplication.CreateBuilder(args);
// Use 0.0.0.0 for Docker/network access; override via ASPNETCORE_URLS env
builder.WebHost.UseUrls(Environment.GetEnvironmentVariable("ASPNETCORE_URLS") ?? "http://0.0.0.0:5000");

builder.Services.AddControllersWithViews();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromHours(8);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<AuthHelper>();
builder.Services.AddScoped<LanguageService>();
builder.Services.AddScoped<TenantProvider>();
builder.Services.AddScoped<PredictionService>();
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite("Data Source=AccountingSystem.db"));

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
}

app.UseStaticFiles();
app.UseRouting();
app.UseSession();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Auth}/{action=Login}/{id?}")
    .WithStaticAssets();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();

    // Seed default company first
    if (!db.Companies.IgnoreQueryFilters().Any())
    {
        var defaultCompany = new Company
        {
            Name = "Default Company",
            NameAr = "الشركة الافتراضية",
            Currency = "EGP",
            CurrencyAr = "جنيه",
            EnableVat = false,
            VatRate = 14,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        db.Companies.Add(defaultCompany);
        db.SaveChanges();

        // Seed host user (cross-tenant admin)
        if (!db.Users.IgnoreQueryFilters().Any())
        {
            var host = new User
            {
                CompanyId = defaultCompany.Id,
                Name = "Admin",
                Email = "admin@company.com",
                Password = BCrypt.Net.BCrypt.HashPassword("admin123"),
                Role = "Admin",
                IsHost = true,
                IsActive = true,
                Language = "ar",
                Theme = "light",
                CreatedAt = DateTime.UtcNow
            };
            db.Users.Add(host);
            db.SaveChanges();

            db.UserPermissions.Add(new UserPermission
            {
                CompanyId = defaultCompany.Id,
                UserId = host.Id,
                CanSales = true, CanPurchases = true, CanInventory = true,
                CanReports = true, CanUsers = true, CanPrices = true,
                CanCustomers = true, CanSuppliers = true, CanTreasury = true,
                CanExpenses = true, CanPayments = true, CanSettings = true,
                CanAuditLog = true, CanExport = true
            });
            db.SaveChanges();
        }

        if (!db.Treasuries.IgnoreQueryFilters().Any())
        {
            db.Treasuries.Add(new Treasury { CompanyId = defaultCompany.Id, Name = "Main Treasury", NameAr = "الخزينة الرئيسية", Balance = 0 });
            db.SaveChanges();
        }

        if (!db.Warehouses.IgnoreQueryFilters().Any())
        {
            db.Warehouses.Add(new Warehouse { CompanyId = defaultCompany.Id, Name = "Main Warehouse", NameAr = "المخزن الرئيسي", Location = "HQ", IsActive = true });
            db.SaveChanges();
        }

        // Demo data
        if (db.Categories.IgnoreQueryFilters().Count() <= 1)
        {
            int cid = defaultCompany.Id;
            var cat1 = new Category { CompanyId = cid, Name = "Electronics", NameAr = "إلكترونيات" };
            var cat2 = new Category { CompanyId = cid, Name = "Food", NameAr = "أطعمة" };
            var cat3 = new Category { CompanyId = cid, Name = "Furniture", NameAr = "أثاث" };
            db.Categories.AddRange(cat1, cat2, cat3);
            db.SaveChanges();

            db.Products.AddRange(
                new Product { CompanyId = cid, Name = "Smartphone", NameAr = "هاتف ذكي", Barcode = "10000001", CategoryId = cat1.Id, SellingPrice = 5000, CostPrice = 3500, CurrentStock = 50, Unit = "piece", CreatedById = 1 },
                new Product { CompanyId = cid, Name = "Laptop", NameAr = "لابتوب", Barcode = "10000002", CategoryId = cat1.Id, SellingPrice = 15000, CostPrice = 11000, CurrentStock = 20, Unit = "piece", CreatedById = 1 },
                new Product { CompanyId = cid, Name = "Headphones", NameAr = "سماعات", Barcode = "10000003", CategoryId = cat1.Id, SellingPrice = 500, CostPrice = 300, CurrentStock = 100, Unit = "piece", CreatedById = 1 },
                new Product { CompanyId = cid, Name = "Rice 5kg", NameAr = "أرز 5 كجم", Barcode = "20000001", CategoryId = cat2.Id, SellingPrice = 80, CostPrice = 60, CurrentStock = 200, Unit = "bag", CreatedById = 1 },
                new Product { CompanyId = cid, Name = "Cooking Oil", NameAr = "زيت طهي", Barcode = "20000002", CategoryId = cat2.Id, SellingPrice = 60, CostPrice = 45, CurrentStock = 150, Unit = "liter", CreatedById = 1 },
                new Product { CompanyId = cid, Name = "Sugar 1kg", NameAr = "سكر 1 كجم", Barcode = "20000003", CategoryId = cat2.Id, SellingPrice = 25, CostPrice = 18, CurrentStock = 300, Unit = "bag", CreatedById = 1 },
                new Product { CompanyId = cid, Name = "Office Desk", NameAr = "مكتب", Barcode = "30000001", CategoryId = cat3.Id, SellingPrice = 2500, CostPrice = 1500, CurrentStock = 15, Unit = "piece", CreatedById = 1 },
                new Product { CompanyId = cid, Name = "Office Chair", NameAr = "كرسي مكتب", Barcode = "30000002", CategoryId = cat3.Id, SellingPrice = 1800, CostPrice = 1000, CurrentStock = 25, Unit = "piece", CreatedById = 1 },
                new Product { CompanyId = cid, Name = "Bookshelf", NameAr = "رف كتب", Barcode = "30000003", CategoryId = cat3.Id, SellingPrice = 1200, CostPrice = 700, CurrentStock = 10, Unit = "piece", CreatedById = 1 },
                new Product { CompanyId = cid, Name = "LED Monitor", NameAr = "شاشة LED", Barcode = "10000004", CategoryId = cat1.Id, SellingPrice = 3500, CostPrice = 2400, CurrentStock = 30, Unit = "piece", CreatedById = 1 }
            );
            db.SaveChanges();

            db.Customers.AddRange(
                new Customer { CompanyId = cid, Name = "Ali Hassan", Phone = "01000000001", Email = "ali@example.com", Address = "Cairo", CreatedById = 1 },
                new Customer { CompanyId = cid, Name = "Mohamed Ali", Phone = "01000000002", Email = "mohamed@example.com", Address = "Alexandria", CreatedById = 1 },
                new Customer { CompanyId = cid, Name = "Sara Ahmed", Phone = "01000000003", Email = "sara@example.com", Address = "Giza", CreatedById = 1 },
                new Customer { CompanyId = cid, Name = "Khaled Omar", Phone = "01000000004", Email = "khaled@example.com", Address = "Luxor", CreatedById = 1 },
                new Customer { CompanyId = cid, Name = "Nora Youssef", Phone = "01000000005", Email = "nora@example.com", Address = "Aswan", CreatedById = 1 }
            );
            db.SaveChanges();

            db.Suppliers.AddRange(
                new Supplier { CompanyId = cid, Name = "Tech Distributor", Phone = "02000000001", Email = "info@techdist.com", Address = "Cairo", CreatedById = 1 },
                new Supplier { CompanyId = cid, Name = "Food Wholesale", Phone = "02000000002", Email = "info@foodwholesale.com", Address = "Alexandria", CreatedById = 1 },
                new Supplier { CompanyId = cid, Name = "Furniture Mart", Phone = "02000000003", Email = "info@furnituremart.com", Address = "Giza", CreatedById = 1 }
            );
            db.SaveChanges();

            db.Currencies.AddRange(
                new Currency { CompanyId = cid, Code = "USD", Name = "US Dollar", NameAr = "دولار أمريكي", Symbol = "$", ExchangeRate = 50, IsDefault = false },
                new Currency { CompanyId = cid, Code = "EGP", Name = "Egyptian Pound", NameAr = "جنيه مصري", Symbol = "ج.م", ExchangeRate = 1, IsDefault = true }
            );
            db.CostCenters.Add(new CostCenter { CompanyId = cid, Name = "General", NameAr = "عام" });
            db.EmailSettings.Add(new EmailSetting { CompanyId = cid });
            db.CostMethodSettings.Add(new CostMethodSetting { CompanyId = cid, Method = "Average" });
            db.SaveChanges();
        }
    }
}

app.Lifetime.ApplicationStarted.Register(() =>
{
    var url = "http://localhost:5000";
    try
    {
        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
        {
            FileName = url,
            UseShellExecute = true
        });
    }
    catch
    {
        if (System.Runtime.InteropServices.RuntimeInformation.IsOSPlatform(System.Runtime.InteropServices.OSPlatform.Windows))
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("cmd", $"/c start {url}") { CreateNoWindow = true });
        }
    }
});

app.Run();
