using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AccountingSystem.Models;

namespace AccountingSystem.Controllers;

public class InstallmentsController : Controller
{
    private readonly AppDbContext _db;
    private readonly AuthHelper _auth;
    private readonly LanguageService _lang;

    public InstallmentsController(AppDbContext db, AuthHelper auth, LanguageService lang)
    {
        _db = db;
        _auth = auth;
        _lang = lang;
    }

    public IActionResult Index()
    {
        if (!_auth.IsLoggedIn() || !_auth.HasPermission("Sales")) return Forbid();
        ViewBag.Lang = _lang;
        var installments = _db.Installments
            .Include(i => i.Sale).ThenInclude(s => s!.Customer)
            .Include(i => i.Payments)
            .OrderByDescending(i => i.CreatedAt).ToList();
        return View(installments);
    }

    [HttpPost]
    public IActionResult Create(int saleId, decimal downPayment, int numberOfInstallments, DateTime startDate)
    {
        if (!_auth.IsLoggedIn() || !_auth.HasPermission("Sales")) return Forbid();
        var sale = _db.Sales.Find(saleId);
        if (sale == null) return NotFound();

        var remaining = sale.GrandTotal - downPayment;
        var installmentAmount = remaining / numberOfInstallments;

        var inst = new Installment
        {
            SaleId = saleId,
            TotalAmount = sale.GrandTotal,
            DownPayment = downPayment,
            NumberOfInstallments = numberOfInstallments,
            InstallmentAmount = Math.Round(installmentAmount, 2),
            StartDate = startDate,
            UserId = _auth.GetCurrentUserId()!.Value,
            CreatedAt = DateTime.UtcNow
        };
        _db.Installments.Add(inst);
        _db.SaveChanges();

        for (int i = 0; i < numberOfInstallments; i++)
        {
            _db.InstallmentPayments.Add(new InstallmentPayment
            {
                InstallmentId = inst.Id,
                DueDate = startDate.AddMonths(i + 1),
                Amount = Math.Round(installmentAmount, 2),
                Status = "Pending"
            });
        }
        _db.SaveChanges();
        return RedirectToAction("Index");
    }

    [HttpPost]
    public IActionResult Pay(int paymentId, decimal amount)
    {
        if (!_auth.IsLoggedIn() || !_auth.HasPermission("Sales")) return Forbid();
        var payment = _db.InstallmentPayments.Include(p => p.Installment).FirstOrDefault(p => p.Id == paymentId);
        if (payment == null) return NotFound();

        payment.PaidAmount = amount;
        payment.PaidDate = DateTime.UtcNow;
        payment.Status = "Paid";

        _db.Transactions.Add(new Transaction
        {
            TreasuryId = 1, Type = "Income", Amount = amount,
            Description = $"Installment payment for Sale #{payment.Installment!.SaleId}",
            Date = DateTime.UtcNow, RelatedTo = "Installment", RelatedId = payment.InstallmentId,
            UserId = _auth.GetCurrentUserId()!.Value
        });

        var allPaid = payment.Installment.Payments!.All(p => p.Status == "Paid");
        if (allPaid) payment.Installment.Status = "Completed";

        _db.SaveChanges();
        return RedirectToAction("Index");
    }
}
