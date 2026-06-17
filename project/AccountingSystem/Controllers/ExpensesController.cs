using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AccountingSystem.Models;

namespace AccountingSystem.Controllers;

public class ExpensesController : Controller
{
    private readonly AppDbContext _db;
    private readonly AuthHelper _auth;
    private readonly LanguageService _lang;

    public ExpensesController(AppDbContext db, AuthHelper auth, LanguageService lang)
    {
        _db = db;
        _auth = auth;
        _lang = lang;
    }

    public IActionResult Index(DateTime? startDate, DateTime? endDate, string? category)
    {
        if (!_auth.IsLoggedIn() || !_auth.HasPermission("Expenses")) return Forbid();
        ViewBag.Lang = _lang;
        ViewBag.StartDate = startDate;
        ViewBag.EndDate = endDate;
        ViewBag.Category = category;

        var query = _db.Expenses.Include(e => e.User).Include(e => e.CostCenter).AsQueryable();
        if (startDate != null) query = query.Where(e => e.Date >= startDate.Value);
        if (endDate != null) query = query.Where(e => e.Date <= endDate.Value);
        if (!string.IsNullOrEmpty(category)) query = query.Where(e => e.Category == category);

        var expenses = query.OrderByDescending(e => e.Date).ToList();
        ViewBag.TotalAmount = expenses.Sum(e => e.Amount);
        return View(expenses);
    }

    public IActionResult Create()
    {
        if (!_auth.IsLoggedIn() || !_auth.HasPermission("Expenses")) return Forbid();
        ViewBag.Lang = _lang;
        ViewBag.CostCenters = _db.CostCenters.Where(c => c.IsActive).ToList();
        return View();
    }

    [HttpPost]
    public IActionResult Create(Expense expense, IFormFile? attachment)
    {
        if (!_auth.IsLoggedIn() || !_auth.HasPermission("Expenses")) return Forbid();

        expense.UserId = _auth.GetCurrentUserId()!.Value;
        expense.CreatedAt = DateTime.UtcNow;

        // Handle attachment upload
        if (attachment != null && attachment.Length > 0)
        {
            var uploadsDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "expenses");
            Directory.CreateDirectory(uploadsDir);
            var fileName = $"{DateTime.Now:yyyyMMddHHmmss}_{attachment.FileName}";
            var filePath = Path.Combine(uploadsDir, fileName);
            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                attachment.CopyTo(stream);
            }
            expense.AttachmentPath = $"/uploads/expenses/{fileName}";
        }

        _db.Expenses.Add(expense);
        _db.SaveChanges();

        // Auto-post to treasury
        var treasury = _db.Treasuries.FirstOrDefault();
        if (treasury != null)
        {
            _db.Transactions.Add(new Transaction
            {
                TreasuryId = treasury.Id,
                Type = "Expense",
                Amount = expense.Amount,
                Description = $"Expense: {expense.Description}",
                Date = expense.Date,
                RelatedTo = "Expense",
                RelatedId = expense.Id,
                IsAutomatic = true,
                UserId = expense.UserId
            });
            treasury.Balance -= expense.Amount;
        }

        _db.SaveChanges();
        _auth.LogAudit("Create", "Expense", expense.Id, $"Created expense: {expense.Description} ({expense.Amount})");
        return RedirectToAction("Index");
    }

    [HttpPost]
    public IActionResult Delete(int id)
    {
        if (!_auth.IsLoggedIn() || !_auth.HasPermission("Expenses")) return Forbid();
        var expense = _db.Expenses.Find(id);
        if (expense != null)
        {
            // Reverse the treasury transaction
            var transaction = _db.Transactions.FirstOrDefault(t => t.RelatedTo == "Expense" && t.RelatedId == id);
            if (transaction != null)
            {
                var treasury = _db.Treasuries.Find(transaction.TreasuryId);
                if (treasury != null) treasury.Balance += expense.Amount;
                _db.Transactions.Remove(transaction);
            }
            _db.Expenses.Remove(expense);
            _db.SaveChanges();
            _auth.LogAudit("Delete", "Expense", id, $"Deleted expense: {expense.Description}");
        }
        return RedirectToAction("Index");
    }
}
