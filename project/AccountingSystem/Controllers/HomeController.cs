using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AccountingSystem.Models;

namespace AccountingSystem.Controllers;

public class HomeController : Controller
{
    private readonly AppDbContext _db;
    private readonly AuthHelper _auth;
    private readonly LanguageService _lang;

    public HomeController(AppDbContext db, AuthHelper auth, LanguageService lang)
    {
        _db = db;
        _auth = auth;
        _lang = lang;
    }

    public IActionResult Index()
    {
        if (!_auth.IsLoggedIn()) return RedirectToAction("Login", "Auth");
        ViewBag.Lang = _lang;

        CheckNotifications();

        var today = DateTime.UtcNow.Date;
        var todaySales = _db.Sales.Where(s => s.Date.Date == today && s.Status == "Active").Sum(s => s.GrandTotal);
        var todayProfit = _db.SaleItems
            .Where(si => si.Sale!.Date.Date == today && si.Sale.Status == "Active")
            .Sum(si => (si.Price - si.Product!.CostPrice) * si.Quantity);
        var totalProducts = _db.Products.Count();
        var totalCustomers = _db.Customers.Count();
        var totalSuppliers = _db.Suppliers.Count();
        var lowStockProducts = _db.Products.Where(p => p.CurrentStock <= p.LowStockAlert).ToList();

        var treasuryBalance = _db.Transactions.Sum(t => t.Type == "Income" ? t.Amount : -t.Amount);
        var totalPurchases = _db.Purchases.Where(p => p.Status == "Active").Sum(p => p.GrandTotal);
        var totalExpenses = _db.Expenses.Sum(e => e.Amount);
        var totalReceivables = _db.Sales.Where(s => s.Status == "Active").Sum(s => s.RemainingAmount);
        var totalPayables = _db.Purchases.Where(p => p.Status == "Active").Sum(p => p.RemainingAmount);

        var recentSales = _db.Sales
            .Include(s => s.Customer)
            .OrderByDescending(s => s.Date)
            .Take(10)
            .ToList();

        var topProducts = _db.SaleItems
            .Include(si => si.Product)
            .GroupBy(si => si.ProductId)
            .Select(g => new { ProductId = g.Key, TotalQty = g.Sum(si => si.Quantity), TotalAmount = g.Sum(si => si.Total) })
            .OrderByDescending(x => x.TotalQty)
            .Take(10)
            .ToList();

        var topProductNames = topProducts.Join(_db.Products, tp => tp.ProductId, p => p.Id, (tp, p) => new { p.Name, p.NameAr, tp.TotalQty, tp.TotalAmount }).ToList();

        var overdueChecks = _db.Checks.Where(c => c.Status == "Pending" && c.DueDate <= DateTime.UtcNow).Count();
        var dueInstallments = _db.InstallmentPayments.Where(p => p.Status == "Pending" && p.DueDate <= DateTime.UtcNow.AddDays(3)).Count();
        var activeWarehouses = _db.Warehouses.Where(w => w.IsActive).ToList();
        var currencies = _db.Currencies.Where(c => c.IsActive).ToList();

        ViewBag.TodaySales = todaySales;
        ViewBag.TodayProfit = todayProfit;
        ViewBag.TotalProducts = totalProducts;
        ViewBag.TotalCustomers = totalCustomers;
        ViewBag.TotalSuppliers = totalSuppliers;
        ViewBag.LowStockProducts = lowStockProducts;
        ViewBag.TreasuryBalance = treasuryBalance;
        ViewBag.TotalPurchases = totalPurchases;
        ViewBag.TotalExpenses = totalExpenses;
        ViewBag.TotalReceivables = totalReceivables;
        ViewBag.TotalPayables = totalPayables;
        ViewBag.RecentSales = recentSales;
        ViewBag.TopProducts = topProductNames;
        ViewBag.OverdueChecks = overdueChecks;
        ViewBag.DueInstallments = dueInstallments;
        ViewBag.Warehouses = activeWarehouses;
        ViewBag.Currencies = currencies;

        return View();
    }

    private void CheckNotifications()
    {
        var today = DateTime.UtcNow.Date;

        // Low stock alerts (using ReorderPoint)
        var lowStock = _db.Products.Where(p => p.CurrentStock <= p.ReorderPoint && p.CurrentStock > 0).ToList();
        foreach (var p in lowStock)
        {
            if (!_db.Notifications.Any(n => n.Entity == "Product" && n.EntityId == p.Id && n.CreatedAt.Date == today))
            {
                _db.Notifications.Add(new Notification
                {
                    Type = "Warning", IsGlobal = true,
                    Title = "Reorder Point Reached", TitleAr = "وصول لحد الطلب",
                    Message = $"Product {p.Name} stock is {p.CurrentStock} (Reorder at: {p.ReorderPoint})",
                    MessageAr = $"المخزون من المنتج {p.NameAr} وصل {p.CurrentStock} (حد الطلب: {p.ReorderPoint})",
                    Link = $"/Products/Edit/{p.Id}",
                    CreatedAt = DateTime.UtcNow
                });
            }
        }

        // Out of stock alerts
        var outOfStock = _db.Products.Where(p => p.CurrentStock <= 0).ToList();
        foreach (var p in outOfStock)
        {
            if (!_db.Notifications.Any(n => n.Entity == "Product" && n.EntityId == p.Id && n.CreatedAt.Date == today && n.Message.Contains("out of stock")))
            {
                _db.Notifications.Add(new Notification
                {
                    Type = "Danger", IsGlobal = true,
                    Title = "Out of Stock", TitleAr = "نفد من المخزون",
                    Message = $"Product {p.Name} is out of stock!",
                    MessageAr = $"المنتج {p.NameAr} نفد من المخزون!",
                    Link = $"/Products/Edit/{p.Id}",
                    CreatedAt = DateTime.UtcNow
                });
            }
        }

        // Due payments (credit sales approaching due date)
        var duePayments = _db.Sales.Where(s => s.Status == "Active" && s.RemainingAmount > 0 && s.DueDate != null && s.DueDate <= today.AddDays(3)).ToList();
        foreach (var s in duePayments)
        {
            if (!_db.Notifications.Any(n => n.Entity == "Sale" && n.EntityId == s.Id && n.CreatedAt.Date == today))
            {
                _db.Notifications.Add(new Notification
                {
                    Type = "Warning", IsGlobal = true,
                    Title = "Payment Due Soon", TitleAr = "استحقاق دفع وشيك",
                    Message = $"Invoice #{s.InvoiceNumber} due on {(s.DueDate?.ToString("yyyy-MM-dd"))}, remaining: {s.RemainingAmount}",
                    MessageAr = $"الفاتورة #{s.InvoiceNumber} تستحق في {(s.DueDate?.ToString("yyyy-MM-dd"))}، المتبقي: {s.RemainingAmount}",
                    Link = $"/Sales/Details/{s.Id}",
                    CreatedAt = DateTime.UtcNow
                });
            }
        }

        // Overdue payments
        var overdue = _db.Sales.Where(s => s.Status == "Active" && s.RemainingAmount > 0 && s.DueDate != null && s.DueDate < today).ToList();
        foreach (var s in overdue)
        {
            if (!_db.Notifications.Any(n => n.Entity == "Sale" && n.EntityId == s.Id && n.CreatedAt.Date == today && n.Type == "Danger"))
            {
                _db.Notifications.Add(new Notification
                {
                    Type = "Danger", IsGlobal = true,
                    Title = "Overdue Payment!", TitleAr = "دفعة متأخرة!",
                    Message = $"Invoice #{s.InvoiceNumber} is overdue since {(s.DueDate?.ToString("yyyy-MM-dd"))}, amount: {s.RemainingAmount}",
                    MessageAr = $"الفاتورة #{s.InvoiceNumber} متأخرة منذ {(s.DueDate?.ToString("yyyy-MM-dd"))}، المبلغ: {s.RemainingAmount}",
                    Link = $"/Sales/Details/{s.Id}",
                    CreatedAt = DateTime.UtcNow
                });
            }
        }

        // Checks due soon
        var dueChecks = _db.Checks.Where(c => c.Status == "Pending" && c.DueDate <= today.AddDays(7)).ToList();
        foreach (var c in dueChecks)
        {
            if (!_db.Notifications.Any(n => n.Entity == "Check" && n.EntityId == c.Id && n.CreatedAt.Date == today))
            {
                _db.Notifications.Add(new Notification
                {
                    Type = "Info", IsGlobal = true,
                    Title = "Check Due Soon", TitleAr = "شيك على وشك الاستحقاق",
                    Message = $"Check #{c.CheckNumber} for {c.Amount} due on {c.DueDate:yyyy-MM-dd}",
                    MessageAr = $"الشيك #{c.CheckNumber} بمبلغ {c.Amount} يستحق في {c.DueDate:yyyy-MM-dd}",
                    Link = "/Checks",
                    CreatedAt = DateTime.UtcNow
                });
            }
        }

        // Warranty expirations
        var nearWarrantyEnd = _db.Products.Where(p => p.WarrantyEnd != null && p.WarrantyEnd <= today.AddDays(30) && p.WarrantyEnd > today).ToList();
        foreach (var p in nearWarrantyEnd)
        {
            if (!_db.Notifications.Any(n => n.Entity == "Product" && n.EntityId == p.Id && n.CreatedAt.Date == today && n.Message.Contains("Warranty")))
            {
                _db.Notifications.Add(new Notification
                {
                    Type = "Warning", IsGlobal = true,
                    Title = "Warranty Expiring", TitleAr = "انتهاء الضمان",
                    Message = $"Product {p.Name} warranty ends on {p.WarrantyEnd:yyyy-MM-dd}",
                    MessageAr = $"ضمان المنتج {p.NameAr} ينتهي في {p.WarrantyEnd:yyyy-MM-dd}",
                    Link = $"/Products/Edit/{p.Id}",
                    CreatedAt = DateTime.UtcNow
                });
            }
        }

        _db.SaveChanges();
    }

    public IActionResult SetLanguage(string lang)
    {
        Response.Cookies.Append("lang", lang, new CookieOptions { Expires = DateTimeOffset.UtcNow.AddYears(1) });
        Response.Cookies.Append("direction", lang == "ar" ? "rtl" : "ltr", new CookieOptions { Expires = DateTimeOffset.UtcNow.AddYears(1) });
        return Redirect(Request.Headers["Referer"].ToString());
    }

    public IActionResult SetTheme(string theme)
    {
        Response.Cookies.Append("theme", theme, new CookieOptions { Expires = DateTimeOffset.UtcNow.AddYears(1) });
        return Redirect(Request.Headers["Referer"].ToString());
    }

    public IActionResult Error()
    {
        return View();
    }

    public IActionResult Help()
    {
        if (!_auth.IsLoggedIn()) return RedirectToAction("Login", "Auth");
        ViewBag.Lang = _lang;
        return View();
    }
}
