using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AccountingSystem.Models;

namespace AccountingSystem.Controllers;

public class PurchasesController : Controller
{
    private readonly AppDbContext _db;
    private readonly AuthHelper _auth;
    private readonly LanguageService _lang;

    public PurchasesController(AppDbContext db, AuthHelper auth, LanguageService lang)
    {
        _db = db;
        _auth = auth;
        _lang = lang;
    }

    public IActionResult Index(int page = 1, string? search = null)
    {
        if (!_auth.IsLoggedIn() || !_auth.HasPermission("Purchases")) return Forbid();
        ViewBag.Lang = _lang;

        var query = _db.Purchases.Include(s => s.Supplier).AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(s => s.InvoiceNumber.Contains(search) || (s.Supplier != null && s.Supplier.Name.Contains(search)));

        var total = query.Count();
        var items = query.OrderByDescending(s => s.Date).Skip((page - 1) * 20).Take(20).ToList();

        return View(new PagedList<Purchase> { Items = items, Page = page, PageSize = 20, TotalCount = total, Search = search });
    }

    public IActionResult Create()
    {
        if (!_auth.IsLoggedIn() || !_auth.HasPermission("Purchases")) return Forbid();
        ViewBag.Lang = _lang;
        ViewBag.Suppliers = _db.Suppliers.OrderBy(c => c.Name).ToList();
        ViewBag.Products = _db.Products.OrderBy(p => p.Name).ToList();
        ViewBag.Warehouses = _db.Warehouses.Where(w => w.IsActive).ToList();
        ViewBag.NextInvoice = "PUR-" + DateTime.Now.ToString("yyyyMMdd-HHmmss");
        return View();
    }

    [HttpPost]
    public IActionResult Create(Purchase purchase, List<int> productIds, List<decimal> quantities, List<decimal> prices)
    {
        if (!_auth.IsLoggedIn() || !_auth.HasPermission("Purchases")) return Forbid();

        purchase.UserId = _auth.GetCurrentUserId()!.Value;
        purchase.CreatedAt = DateTime.UtcNow;
        purchase.Status = "Active";
        purchase.Total = 0;

        _db.Purchases.Add(purchase);
        _db.SaveChanges();

        decimal total = 0;
        var warehouseId = purchase.WarehouseId ?? _db.Warehouses.FirstOrDefault()?.Id ?? 0;

        for (int i = 0; i < productIds.Count; i++)
        {
            var product = _db.Products.Find(productIds[i]);
            if (product == null) continue;
            var itemTotal = quantities[i] * prices[i];
            _db.PurchaseItems.Add(new PurchaseItem { PurchaseId = purchase.Id, ProductId = productIds[i], Quantity = quantities[i], Price = prices[i], Total = itemTotal });
            product.CurrentStock += quantities[i];

            if (warehouseId > 0)
            {
                var ws = _db.WarehouseStocks.FirstOrDefault(x => x.ProductId == productIds[i] && x.WarehouseId == warehouseId);
                if (ws != null) ws.Quantity += quantities[i];
                else _db.WarehouseStocks.Add(new WarehouseStock { ProductId = productIds[i], WarehouseId = warehouseId, Quantity = quantities[i] });
            }

            _db.StockMovements.Add(new StockMovement
            {
                ProductId = productIds[i], ToWarehouseId = warehouseId > 0 ? warehouseId : null,
                Type = "In", Quantity = quantities[i], Reference = "Purchase", ReferenceId = purchase.Id,
                Date = DateTime.UtcNow, UserId = purchase.UserId, Notes = $"Purchase #{purchase.InvoiceNumber}"
            });
            total += itemTotal;
        }

        purchase.Total = total;
        purchase.GrandTotal = total - purchase.Discount + purchase.Tax;
        purchase.RemainingAmount = purchase.GrandTotal - purchase.PaidAmount;
        _db.SaveChanges();

        if (purchase.PaidAmount > 0)
        {
            var treasury = _db.Treasuries.FirstOrDefault();
            if (treasury != null)
            {
                _db.Transactions.Add(new Transaction { TreasuryId = treasury.Id, Type = "Expense", Amount = purchase.PaidAmount, Description = $"Purchase #{purchase.InvoiceNumber}", Date = DateTime.UtcNow, RelatedTo = "Purchase", RelatedId = purchase.Id, IsAutomatic = true, UserId = purchase.UserId });
                treasury.Balance -= purchase.PaidAmount;
            }
        }

        if (purchase.SupplierId != null)
        {
            var supplier = _db.Suppliers.Find(purchase.SupplierId);
            if (supplier != null) supplier.TotalSales += purchase.GrandTotal;
        }

        _db.SaveChanges();
        _auth.LogAudit("Create", "Purchase", purchase.Id, $"Created purchase invoice {purchase.InvoiceNumber}");
        return RedirectToAction("Details", new { id = purchase.Id });
    }

    public IActionResult Details(int id)
    {
        if (!_auth.IsLoggedIn() || !_auth.HasPermission("Purchases")) return Forbid();
        ViewBag.Lang = _lang;
        var purchase = _db.Purchases.Include(s => s.Supplier).Include(s => s.Items)!.ThenInclude(si => si.Product).Include(s => s.User).Include(s => s.Warehouse).FirstOrDefault(s => s.Id == id);
        if (purchase == null) return NotFound();
        return View(purchase);
    }

    [HttpPost]
    public IActionResult Delete(int id)
    {
        if (!_auth.IsLoggedIn() || !_auth.HasPermission("Purchases")) return Forbid();
        var purchase = _db.Purchases.Include(s => s.Items).FirstOrDefault(s => s.Id == id);
        if (purchase != null)
        {
            foreach (var item in purchase.Items!) { var p = _db.Products.Find(item.ProductId); if (p != null) p.CurrentStock -= item.Quantity; }
            _db.Purchases.Remove(purchase); _db.SaveChanges();
            _auth.LogAudit("Delete", "Purchase", id, $"Deleted purchase invoice {purchase.InvoiceNumber}");
        }
        return RedirectToAction("Index");
    }
}
