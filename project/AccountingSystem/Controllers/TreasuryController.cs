using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AccountingSystem.Models;

namespace AccountingSystem.Controllers;

public class TreasuryController : Controller
{
    private readonly AppDbContext _db;
    private readonly AuthHelper _auth;
    private readonly LanguageService _lang;

    public TreasuryController(AppDbContext db, AuthHelper auth, LanguageService lang)
    {
        _db = db;
        _auth = auth;
        _lang = lang;
    }

    public IActionResult Index()
    {
        if (!_auth.IsLoggedIn() || !_auth.HasPermission("Treasury")) return Forbid();
        ViewBag.Lang = _lang;
        var treasuries = _db.Treasuries.ToList();
        ViewBag.Transactions = _db.Transactions.Include(t => t.User).OrderByDescending(t => t.Date).Take(50).ToList();

        // Calculate actual balance from transactions
        var calculatedBalance = _db.Transactions.Sum(t => t.Type == "Income" ? t.Amount : -t.Amount);
        ViewBag.CalculatedBalance = calculatedBalance;

        return View(treasuries);
    }

    // Treasury is now read-only - all transactions come from Sales, Purchases, Expenses, Payments, Returns
    // No manual AddTransaction endpoint
}
