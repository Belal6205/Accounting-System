using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AccountingSystem.Models;

namespace AccountingSystem.Controllers;

public class SmartController : Controller
{
    private readonly AppDbContext _db;
    private readonly AuthHelper _auth;
    private readonly LanguageService _lang;
    private readonly PredictionService _prediction;

    public SmartController(AppDbContext db, AuthHelper auth, LanguageService lang, PredictionService prediction)
    {
        _db = db;
        _auth = auth;
        _lang = lang;
        _prediction = prediction;
    }

    public IActionResult Index()
    {
        if (!_auth.IsLoggedIn()) return Forbid();
        ViewBag.Lang = _lang;

        var raw = _db.Products.Select(p => new
        {
            Product = p,
            TotalSold = _db.SaleItems.Where(si => si.ProductId == p.Id && si.Sale!.Status == "Active").Sum(si => si.Quantity),
            MonthlyAvgSold = _db.SaleItems.Where(si => si.ProductId == p.Id && si.Sale!.Status == "Active" && si.Sale.Date > DateTime.UtcNow.AddMonths(-3))
                .GroupBy(si => new { si.Sale!.Date.Year, si.Sale.Date.Month })
                .Average(g => (double?)g.Sum(si => si.Quantity)) ?? 0
        }).ToList();

        var productAnalytics = raw.Select(pa =>
        {
            var days = 999;
            if (pa.MonthlyAvgSold > 0)
            {
                var dailyAvg = (decimal)pa.MonthlyAvgSold / 30;
                if (dailyAvg > 0) days = (int)(pa.Product.CurrentStock / dailyAvg);
            }
            return new { pa.Product, pa.TotalSold, pa.MonthlyAvgSold, DaysUntilStockout = days };
        }).ToList();

        ViewBag.ProductAnalytics = productAnalytics.OrderBy(p => p.DaysUntilStockout).ToList();
        return View();
    }

    public IActionResult CustomerAnalysis()
    {
        if (!_auth.IsLoggedIn()) return Forbid();
        ViewBag.Lang = _lang;

        var topCustomers = _db.Customers
            .Select(c => new {
                Customer = c,
                TotalSpent = _db.Sales.Where(s => s.CustomerId == c.Id && s.Status == "Active").Sum(s => s.GrandTotal),
                InvoiceCount = _db.Sales.Count(s => s.CustomerId == c.Id && s.Status == "Active"),
                LastPurchase = _db.Sales.Where(s => s.CustomerId == c.Id && s.Status == "Active")
                    .OrderByDescending(s => s.Date).Select(s => (DateTime?)s.Date).FirstOrDefault()
            })
            .OrderByDescending(c => c.TotalSpent)
            .ToList();

        var inactiveCustomers = topCustomers.Where(c => c.LastPurchase == null || c.LastPurchase < DateTime.UtcNow.AddMonths(-3)).ToList();
        var overdueCustomers = _db.Sales
            .Where(s => s.Status == "Active" && s.RemainingAmount > 0 && s.DueDate != null && s.DueDate < DateTime.UtcNow)
            .Include(s => s.Customer)
            .Select(s => new { s.Customer, s.RemainingAmount, s.DueDate, s.InvoiceNumber })
            .ToList();

        ViewBag.TopCustomers = topCustomers.Take(20).ToList();
        ViewBag.InactiveCustomers = inactiveCustomers;
        ViewBag.OverdueCustomers = overdueCustomers;

        return View();
    }

    [HttpPost]
    public IActionResult SendEmail(int customerId, string subject, string body, string attachmentType)
    {
        if (!_auth.IsLoggedIn() || !_auth.HasPermission("Sales")) return Forbid();

        var customer = _db.Customers.Find(customerId);
        if (customer == null || string.IsNullOrEmpty(customer.Email))
            return Json(new { success = false, message = "Customer has no email" });

        try
        {
            var settings = _db.EmailSettings.FirstOrDefault(s => s.IsActive);
            if (settings == null)
                return Json(new { success = false, message = "Email settings not configured" });

            using var smtp = new System.Net.Mail.SmtpClient(settings.SmtpServer, settings.SmtpPort);
            smtp.Credentials = new System.Net.NetworkCredential(settings.SmtpUsername, settings.SmtpPassword);
            smtp.EnableSsl = settings.UseSsl;

            var mail = new System.Net.Mail.MailMessage();
            mail.From = new System.Net.Mail.MailAddress(settings.FromEmail, settings.FromName);
            mail.To.Add(customer.Email);
            mail.Subject = subject;
            mail.Body = body;
            mail.IsBodyHtml = true;

            smtp.Send(mail);
            _auth.LogAudit("SendEmail", "Customer", customerId, $"Sent email to {customer.Email}");
            return Json(new { success = true });
        }
        catch (Exception ex)
        {
            return Json(new { success = false, message = ex.Message });
        }
    }

    public async Task<IActionResult> Predictions()
    {
        if (!_auth.IsLoggedIn() || !_auth.HasPermission("Reports")) return Forbid();
        ViewBag.Lang = _lang;
        await _prediction.GenerateAndCachePredictionsAsync();
        var forecasts = await _prediction.ForecastSalesAsync();
        var stockOuts = await _prediction.PredictStockOutAsync();
        ViewBag.Forecasts = forecasts;
        ViewBag.StockOuts = stockOuts;
        return View();
    }

    public IActionResult SuggestPurchase()
    {
        if (!_auth.IsLoggedIn() || !_auth.HasPermission("Purchases")) return Forbid();
        ViewBag.Lang = _lang;

        var suggestions = _db.Products
            .Where(p => p.CurrentStock <= p.LowStockAlert * 2)
            .Select(p => new {
                Product = p,
                SuggestedQty = (int)Math.Ceiling(p.LowStockAlert * 3 - p.CurrentStock),
                MonthlySales = _db.SaleItems
                    .Where(si => si.ProductId == p.Id && si.Sale!.Status == "Active" && si.Sale.Date > DateTime.UtcNow.AddMonths(-1))
                    .Sum(si => si.Quantity)
            })
            .Where(p => p.SuggestedQty > 0)
            .OrderByDescending(p => p.MonthlySales)
            .ToList();

        ViewBag.Suggestions = suggestions;
        return View();
    }

    public async Task<IActionResult> CashFlow()
    {
        if (!_auth.IsLoggedIn() || !_auth.HasPermission("Reports")) return Forbid();
        ViewBag.Lang = _lang;
        var result = await _prediction.PredictCashFlowAsync();
        return View(result);
    }

    public async Task<IActionResult> CreditRisk()
    {
        if (!_auth.IsLoggedIn() || !_auth.HasPermission("Reports")) return Forbid();
        ViewBag.Lang = _lang;
        var results = await _prediction.AnalyzeCreditRiskAsync();
        return View(results);
    }

    public async Task<IActionResult> Anomalies()
    {
        if (!_auth.IsLoggedIn() || !_auth.HasPermission("Reports")) return Forbid();
        ViewBag.Lang = _lang;
        var results = await _prediction.DetectAnomaliesAsync();
        return View(results);
    }
}
