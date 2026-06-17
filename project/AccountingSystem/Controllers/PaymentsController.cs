using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AccountingSystem.Models;

namespace AccountingSystem.Controllers;

public class PaymentsController : Controller
{
    private readonly AppDbContext _db;
    private readonly AuthHelper _auth;
    private readonly LanguageService _lang;

    public PaymentsController(AppDbContext db, AuthHelper auth, LanguageService lang)
    {
        _db = db;
        _auth = auth;
        _lang = lang;
    }

    public IActionResult Index(DateTime? startDate, DateTime? endDate, string? type)
    {
        if (!_auth.IsLoggedIn() || !_auth.HasPermission("Payments")) return Forbid();
        ViewBag.Lang = _lang;
        ViewBag.StartDate = startDate;
        ViewBag.EndDate = endDate;
        ViewBag.Type = type;

        var query = _db.PaymentRecords.Include(p => p.Customer).Include(p => p.Supplier).Include(p => p.User).AsQueryable();
        if (startDate != null) query = query.Where(p => p.Date >= startDate.Value);
        if (endDate != null) query = query.Where(p => p.Date <= endDate.Value);
        if (!string.IsNullOrEmpty(type)) query = query.Where(p => p.Type == type);

        var payments = query.OrderByDescending(p => p.Date).ToList();
        return View(payments);
    }

    public IActionResult Create()
    {
        if (!_auth.IsLoggedIn() || !_auth.HasPermission("Payments")) return Forbid();
        ViewBag.Lang = _lang;
        ViewBag.Customers = _db.Customers.OrderBy(c => c.Name).ToList();
        ViewBag.Suppliers = _db.Suppliers.OrderBy(s => s.Name).ToList();
        return View();
    }

    [HttpPost]
    public IActionResult Create(PaymentRecord payment)
    {
        if (!_auth.IsLoggedIn() || !_auth.HasPermission("Payments")) return Forbid();

        payment.UserId = _auth.GetCurrentUserId()!.Value;
        payment.CreatedAt = DateTime.UtcNow;
        _db.PaymentRecords.Add(payment);
        _db.SaveChanges();

        var treasury = _db.Treasuries.FirstOrDefault();
        if (treasury != null)
        {
            if (payment.Type == "CustomerPayment")
            {
                // Customer paying us = Income
                _db.Transactions.Add(new Transaction
                {
                    TreasuryId = treasury.Id,
                    Type = "Income",
                    Amount = payment.Amount,
                    Description = $"Customer Payment - {_db.Customers.Find(payment.CustomerId)?.Name ?? ""}",
                    Date = payment.Date,
                    RelatedTo = "Payment",
                    RelatedId = payment.Id,
                    IsAutomatic = true,
                    UserId = payment.UserId
                });
                treasury.Balance += payment.Amount;
            }
            else if (payment.Type == "SupplierPayment")
            {
                // Paying supplier = Expense
                _db.Transactions.Add(new Transaction
                {
                    TreasuryId = treasury.Id,
                    Type = "Expense",
                    Amount = payment.Amount,
                    Description = $"Supplier Payment - {_db.Suppliers.Find(payment.SupplierId)?.Name ?? ""}",
                    Date = payment.Date,
                    RelatedTo = "Payment",
                    RelatedId = payment.Id,
                    IsAutomatic = true,
                    UserId = payment.UserId
                });
                treasury.Balance -= payment.Amount;
            }
        }

        _db.SaveChanges();
        _auth.LogAudit("Create", "Payment", payment.Id, $"Created {payment.Type} of {payment.Amount}");
        return RedirectToAction("Index");
    }
}
