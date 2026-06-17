using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AccountingSystem.Models;

namespace AccountingSystem.Controllers;

public class SalesController : Controller
{
    private readonly AppDbContext _db;
    private readonly AuthHelper _auth;
    private readonly LanguageService _lang;

    public SalesController(AppDbContext db, AuthHelper auth, LanguageService lang)
    {
        _db = db;
        _auth = auth;
        _lang = lang;
    }

    public IActionResult Index(int page = 1, string? search = null)
    {
        if (!_auth.IsLoggedIn() || !_auth.HasPermission("Sales")) return Forbid();
        ViewBag.Lang = _lang;

        var query = _db.Sales.Include(s => s.Customer).AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(s => s.InvoiceNumber.Contains(search) || (s.Customer != null && s.Customer.Name.Contains(search)));

        var total = query.Count();
        var items = query.OrderByDescending(s => s.Date).Skip((page - 1) * 20).Take(20).ToList();

        return View(new PagedList<Sale> { Items = items, Page = page, PageSize = 20, TotalCount = total, Search = search });
    }

    public IActionResult Create()
    {
        if (!_auth.IsLoggedIn() || !_auth.HasPermission("Sales")) return Forbid();
        ViewBag.Lang = _lang;
        ViewBag.Customers = _db.Customers.OrderBy(c => c.Name).ToList();
        ViewBag.Products = _db.Products.Where(p => p.CurrentStock > 0).OrderBy(p => p.Name).ToList();
        ViewBag.Warehouses = _db.Warehouses.Where(w => w.IsActive).ToList();
        ViewBag.NextInvoice = "INV-" + DateTime.Now.ToString("yyyyMMdd-HHmmss");
        return View();
    }

    [HttpPost]
    public IActionResult Create(Sale sale, List<int> productIds, List<decimal> quantities, List<decimal> prices)
    {
        if (!_auth.IsLoggedIn() || !_auth.HasPermission("Sales")) return Forbid();

        sale.UserId = _auth.GetCurrentUserId()!.Value;
        sale.CreatedAt = DateTime.UtcNow;
        sale.Status = "Active";
        sale.Total = 0;

        _db.Sales.Add(sale);
        _db.SaveChanges();

        decimal total = 0;
        var warehouseId = sale.WarehouseId ?? _db.Warehouses.FirstOrDefault()?.Id ?? 0;

        for (int i = 0; i < productIds.Count; i++)
        {
            var product = _db.Products.Find(productIds[i]);
            if (product == null) continue;
            var itemTotal = quantities[i] * prices[i];
            _db.SaleItems.Add(new SaleItem { SaleId = sale.Id, ProductId = productIds[i], Quantity = quantities[i], Price = prices[i], Total = itemTotal });
            product.CurrentStock -= quantities[i];

            if (warehouseId > 0)
            {
                var ws = _db.WarehouseStocks.FirstOrDefault(x => x.ProductId == productIds[i] && x.WarehouseId == warehouseId);
                if (ws != null) ws.Quantity -= quantities[i];
            }

            _db.StockMovements.Add(new StockMovement
            {
                ProductId = productIds[i], FromWarehouseId = warehouseId > 0 ? warehouseId : null,
                Type = "Out", Quantity = quantities[i], Reference = "Sale", ReferenceId = sale.Id,
                Date = DateTime.UtcNow, UserId = sale.UserId, Notes = $"Sale #{sale.InvoiceNumber}"
            });
            total += itemTotal;
        }

        sale.Total = total;
        sale.GrandTotal = total - sale.Discount + sale.Tax;
        sale.RemainingAmount = sale.GrandTotal - sale.PaidAmount;
        _db.SaveChanges();

        if (sale.PaidAmount > 0)
        {
            var treasury = _db.Treasuries.FirstOrDefault();
            if (treasury != null)
            {
                _db.Transactions.Add(new Transaction { TreasuryId = treasury.Id, Type = "Income", Amount = sale.PaidAmount, Description = $"Sale #{sale.InvoiceNumber}", Date = DateTime.UtcNow, RelatedTo = "Sale", RelatedId = sale.Id, IsAutomatic = true, UserId = sale.UserId });
                treasury.Balance += sale.PaidAmount;
            }
        }

        if (sale.CustomerId != null)
        {
            var customer = _db.Customers.Find(sale.CustomerId);
            if (customer != null) customer.TotalPurchases += sale.GrandTotal;
        }

        _db.SaveChanges();
        _auth.LogAudit("Create", "Sale", sale.Id, $"Created sale invoice {sale.InvoiceNumber}");
        return RedirectToAction("Details", new { id = sale.Id });
    }

    public IActionResult Details(int id)
    {
        if (!_auth.IsLoggedIn() || !_auth.HasPermission("Sales")) return Forbid();
        ViewBag.Lang = _lang;
        var sale = _db.Sales.Include(s => s.Customer).Include(s => s.Items)!.ThenInclude(si => si.Product).Include(s => s.User).Include(s => s.Warehouse).FirstOrDefault(s => s.Id == id);
        if (sale == null) return NotFound();
        return View(sale);
    }

    [HttpPost]
    public IActionResult Delete(int id)
    {
        if (!_auth.IsLoggedIn() || !_auth.HasPermission("Sales")) return Forbid();
        var sale = _db.Sales.Include(s => s.Items).FirstOrDefault(s => s.Id == id);
        if (sale != null)
        {
            foreach (var item in sale.Items!) { var p = _db.Products.Find(item.ProductId); if (p != null) p.CurrentStock += item.Quantity; }
            _db.Sales.Remove(sale); _db.SaveChanges();
            _auth.LogAudit("Delete", "Sale", id, $"Deleted sale invoice {sale.InvoiceNumber}");
        }
        return RedirectToAction("Index");
    }
}
