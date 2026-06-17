using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AccountingSystem.Models;

namespace AccountingSystem.Controllers;

public class ChecksController : Controller
{
    private readonly AppDbContext _db;
    private readonly AuthHelper _auth;
    private readonly LanguageService _lang;

    public ChecksController(AppDbContext db, AuthHelper auth, LanguageService lang)
    {
        _db = db;
        _auth = auth;
        _lang = lang;
    }

    public IActionResult Index()
    {
        if (!_auth.IsLoggedIn() || !_auth.HasPermission("Treasury")) return Forbid();
        ViewBag.Lang = _lang;
        var checks = _db.Checks
            .Include(c => c.Customer).Include(c => c.Supplier)
            .Include(c => c.User)
            .OrderByDescending(c => c.DueDate)
            .ToList();
        return View(checks);
    }

    public IActionResult Create()
    {
        if (!_auth.IsLoggedIn() || !_auth.HasPermission("Treasury")) return Forbid();
        ViewBag.Lang = _lang;
        ViewBag.Customers = _db.Customers.ToList();
        ViewBag.Suppliers = _db.Suppliers.ToList();
        return View();
    }

    [HttpPost]
    public IActionResult Create(Check check)
    {
        if (!_auth.IsLoggedIn() || !_auth.HasPermission("Treasury")) return Forbid();
        check.UserId = _auth.GetCurrentUserId()!.Value;
        check.CreatedAt = DateTime.UtcNow;
        _db.Checks.Add(check);
        _db.SaveChanges();
        _auth.LogAudit("Create", "Check", check.Id, $"Check {check.CheckNumber}");
        return RedirectToAction("Index");
    }

    [HttpPost]
    public IActionResult UpdateStatus(int id, string status)
    {
        if (!_auth.IsLoggedIn() || !_auth.HasPermission("Treasury")) return Forbid();
        var check = _db.Checks.Find(id);
        if (check != null)
        {
            check.Status = status;
            _db.SaveChanges();
            if (status == "Cleared" && check.Type == "Incoming")
            {
                _db.Transactions.Add(new Transaction
                {
                    TreasuryId = 1, Type = "Income", Amount = check.Amount,
                    Description = $"Check cleared #{check.CheckNumber}",
                    Date = DateTime.UtcNow, RelatedTo = "Check", RelatedId = check.Id,
                    UserId = _auth.GetCurrentUserId()!.Value
                });
            }
            _db.SaveChanges();
        }
        return RedirectToAction("Index");
    }
}
