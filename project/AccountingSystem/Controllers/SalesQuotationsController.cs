using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AccountingSystem.Models;

namespace AccountingSystem.Controllers;

public class SalesQuotationsController : Controller
{
    private readonly AppDbContext _db;
    private readonly AuthHelper _auth;
    private readonly LanguageService _lang;

    public SalesQuotationsController(AppDbContext db, AuthHelper auth, LanguageService lang)
    {
        _db = db;
        _auth = auth;
        _lang = lang;
    }

    public IActionResult Index(int page = 1, string? search = null)
    {
        if (!_auth.IsLoggedIn() || !_auth.HasPermission("Sales")) return Forbid();
        ViewBag.Lang = _lang;

        var query = _db.SalesQuotations.Include(q => q.Customer).Include(q => q.User).AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(q => q.QuoteNumber.Contains(search) || (q.Customer != null && q.Customer.Name.Contains(search)));

        query = query.OrderByDescending(q => q.Date);

        var total = query.Count();
        var items = query.Skip((page - 1) * 20).Take(20).ToList();

        return View(new PagedList<SalesQuotation>
        {
            Items = items, Page = page, PageSize = 20, TotalCount = total, Search = search
        });
    }

    public IActionResult Create()
    {
        if (!_auth.IsLoggedIn() || !_auth.HasPermission("Sales")) return Forbid();
        ViewBag.Lang = _lang;
        ViewBag.Customers = _db.Customers.OrderBy(c => c.Name).ToList();
        ViewBag.Products = _db.Products.Where(p => p.CurrentStock > 0).OrderBy(p => p.Name).ToList();
        ViewBag.NextQuote = "Q-" + DateTime.Now.ToString("yyyyMMdd-HHmmss");
        return View();
    }

    [HttpPost]
    public IActionResult Create(SalesQuotation quote, List<int> productIds, List<decimal> quantities, List<decimal> prices)
    {
        if (!_auth.IsLoggedIn() || !_auth.HasPermission("Sales")) return Forbid();

        quote.UserId = _auth.GetCurrentUserId()!.Value;
        quote.CreatedAt = DateTime.UtcNow;
        quote.Status = "Draft";
        quote.Total = 0;

        _db.SalesQuotations.Add(quote);
        _db.SaveChanges();

        decimal total = 0;
        for (int i = 0; i < productIds.Count; i++)
        {
            var itemTotal = quantities[i] * prices[i];
            _db.SalesQuotationItems.Add(new SalesQuotationItem
            {
                SalesQuotationId = quote.Id, ProductId = productIds[i],
                Quantity = quantities[i], Price = prices[i], Total = itemTotal
            });
            total += itemTotal;
        }

        quote.Total = total;
        quote.GrandTotal = total - quote.Discount + quote.Tax;

        _db.SaveChanges();
        _auth.LogAudit("Create", "SalesQuotation", quote.Id, $"Created quotation {quote.QuoteNumber}");
        return RedirectToAction("Details", new { id = quote.Id });
    }

    public IActionResult Details(int id)
    {
        if (!_auth.IsLoggedIn() || !_auth.HasPermission("Sales")) return Forbid();
        ViewBag.Lang = _lang;
        var quote = _db.SalesQuotations
            .Include(q => q.Customer)
            .Include(q => q.Items)!.ThenInclude(qi => qi.Product)
            .Include(q => q.User)
            .Include(q => q.ConvertedSale)
            .FirstOrDefault(q => q.Id == id);
        if (quote == null) return NotFound();
        return View(quote);
    }

    [HttpPost]
    public IActionResult ConvertToSale(int id)
    {
        if (!_auth.IsLoggedIn() || !_auth.HasPermission("Sales")) return Forbid();

        var quote = _db.SalesQuotations.Include(q => q.Items).FirstOrDefault(q => q.Id == id);
        if (quote == null || quote.Status == "Converted" || quote.Status == "Cancelled") return BadRequest();

        var sale = new Sale
        {
            InvoiceNumber = "INV-" + DateTime.Now.ToString("yyyyMMdd-HHmmss"),
            CustomerId = quote.CustomerId, Date = DateTime.UtcNow,
            Total = quote.Total, Discount = quote.Discount, Tax = quote.Tax,
            GrandTotal = quote.GrandTotal, Status = "Active",
            UserId = _auth.GetCurrentUserId()!.Value, CreatedAt = DateTime.UtcNow
        };

        _db.Sales.Add(sale);
        _db.SaveChanges();

        foreach (var item in quote.Items!)
        {
            _db.SaleItems.Add(new SaleItem
            {
                SaleId = sale.Id, ProductId = item.ProductId,
                Quantity = item.Quantity, Price = item.Price, Total = item.Total
            });
        }

        quote.ConvertedSaleId = sale.Id;
        quote.Status = "Converted";
        _db.SaveChanges();
        _auth.LogAudit("ConvertToSale", "SalesQuotation", quote.Id, $"Converted quotation {quote.QuoteNumber} to sale #{sale.InvoiceNumber}");
        return RedirectToAction("Details", "Sales", new { id = sale.Id });
    }

    [HttpPost]
    public IActionResult Cancel(int id)
    {
        if (!_auth.IsLoggedIn() || !_auth.HasPermission("Sales")) return Forbid();
        var quote = _db.SalesQuotations.Find(id);
        if (quote == null) return NotFound();
        quote.Status = "Cancelled";
        _db.SaveChanges();
        _auth.LogAudit("Cancel", "SalesQuotation", quote.Id, $"Cancelled quotation {quote.QuoteNumber}");
        return RedirectToAction("Index");
    }
}
