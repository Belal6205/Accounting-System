using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AccountingSystem.Models;

namespace AccountingSystem.Controllers;

public class PurchaseOrdersController : Controller
{
    private readonly AppDbContext _db;
    private readonly AuthHelper _auth;
    private readonly LanguageService _lang;

    public PurchaseOrdersController(AppDbContext db, AuthHelper auth, LanguageService lang)
    {
        _db = db;
        _auth = auth;
        _lang = lang;
    }

    public IActionResult Index(int page = 1, string? search = null)
    {
        if (!_auth.IsLoggedIn() || !_auth.HasPermission("Purchases")) return Forbid();
        ViewBag.Lang = _lang;

        var query = _db.PurchaseOrders
            .Include(po => po.Supplier)
            .Include(po => po.User)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(po => po.OrderNumber.Contains(search) || (po.Supplier != null && po.Supplier.Name.Contains(search)));

        query = query.OrderByDescending(po => po.Date);

        int pageSize = 20;
        int total = query.Count();
        var items = query.Skip((page - 1) * pageSize).Take(pageSize).ToList();

        return View(new PagedList<PurchaseOrder>
        {
            Items = items, Page = page, PageSize = pageSize, TotalCount = total, Search = search
        });
    }

    public IActionResult Create()
    {
        if (!_auth.IsLoggedIn() || !_auth.HasPermission("Purchases")) return Forbid();
        ViewBag.Lang = _lang;
        ViewBag.Suppliers = _db.Suppliers.OrderBy(s => s.Name).ToList();
        ViewBag.Products = _db.Products.OrderBy(p => p.Name).ToList();
        ViewBag.NextOrder = "PO-" + DateTime.Now.ToString("yyyyMMdd-HHmmss");
        return View();
    }

    [HttpPost]
    public IActionResult Create(PurchaseOrder order, List<int> productIds, List<decimal> quantities, List<decimal> prices)
    {
        if (!_auth.IsLoggedIn() || !_auth.HasPermission("Purchases")) return Forbid();

        order.UserId = _auth.GetCurrentUserId()!.Value;
        order.CreatedAt = DateTime.UtcNow;
        order.Status = "Draft";
        order.Total = 0;

        _db.PurchaseOrders.Add(order);
        _db.SaveChanges();

        decimal total = 0;
        for (int i = 0; i < productIds.Count; i++)
        {
            if (productIds[i] <= 0) continue;
            var itemTotal = quantities[i] * prices[i];
            _db.PurchaseOrderItems.Add(new PurchaseOrderItem
            {
                PurchaseOrderId = order.Id,
                ProductId = productIds[i],
                Quantity = quantities[i],
                Price = prices[i],
                Total = itemTotal
            });
            total += itemTotal;
        }

        order.Total = total;
        order.GrandTotal = total - order.Discount + order.Tax;

        _db.SaveChanges();
        _auth.LogAudit("Create", "PurchaseOrder", order.Id, $"Created purchase order {order.OrderNumber}");
        return RedirectToAction("Details", new { id = order.Id });
    }

    public IActionResult Details(int id)
    {
        if (!_auth.IsLoggedIn() || !_auth.HasPermission("Purchases")) return Forbid();
        ViewBag.Lang = _lang;
        var order = _db.PurchaseOrders
            .Include(po => po.Supplier)
            .Include(po => po.Items)!.ThenInclude(i => i.Product)
            .Include(po => po.User)
            .FirstOrDefault(po => po.Id == id);
        if (order == null) return NotFound();
        return View(order);
    }

    [HttpPost]
    public IActionResult ConvertToPurchase(int id)
    {
        if (!_auth.IsLoggedIn() || !_auth.HasPermission("Purchases")) return Forbid();

        var order = _db.PurchaseOrders.Include(po => po.Items).FirstOrDefault(po => po.Id == id);
        if (order == null) return NotFound();
        if (order.Status == "Converted" || order.Status == "Cancelled") return BadRequest();

        var purchase = new Purchase
        {
            InvoiceNumber = order.OrderNumber.Replace("PO-", "PUR-"),
            SupplierId = order.SupplierId,
            Date = DateTime.UtcNow,
            Total = order.Total,
            Discount = order.Discount,
            Tax = order.Tax,
            TaxRate = 0,
            GrandTotal = order.GrandTotal,
            PaymentType = "Cash",
            PaidAmount = 0,
            RemainingAmount = order.GrandTotal,
            Status = "Active",
            UserId = _auth.GetCurrentUserId()!.Value,
            CreatedAt = DateTime.UtcNow
        };

        _db.Purchases.Add(purchase);
        _db.SaveChanges();

        foreach (var item in order.Items!)
        {
            var product = _db.Products.Find(item.ProductId);
            if (product != null) product.CurrentStock += item.Quantity;

            _db.PurchaseItems.Add(new PurchaseItem
            {
                PurchaseId = purchase.Id, ProductId = item.ProductId,
                Quantity = item.Quantity, Price = item.Price, Total = item.Total
            });

            _db.StockMovements.Add(new StockMovement
            {
                ProductId = item.ProductId, Type = "In", Quantity = item.Quantity,
                Reference = "PurchaseOrder", ReferenceId = order.Id,
                Date = DateTime.UtcNow, UserId = purchase.UserId,
                Notes = $"From PO #{order.OrderNumber}"
            });
        }

        if (order.SupplierId != null)
        {
            var supplier = _db.Suppliers.Find(order.SupplierId);
            if (supplier != null) supplier.TotalSales += purchase.GrandTotal;
        }

        order.ConvertedPurchaseId = purchase.Id;
        order.Status = "Converted";

        _db.SaveChanges();
        _auth.LogAudit("ConvertToPurchase", "PurchaseOrder", order.Id, $"Converted PO {order.OrderNumber} to purchase {purchase.InvoiceNumber}");
        return RedirectToAction("Details", "Purchases", new { id = purchase.Id });
    }

    [HttpPost]
    public IActionResult Cancel(int id)
    {
        if (!_auth.IsLoggedIn() || !_auth.HasPermission("Purchases")) return Forbid();

        var order = _db.PurchaseOrders.Find(id);
        if (order == null || order.Status == "Converted" || order.Status == "Cancelled") return BadRequest();

        order.Status = "Cancelled";
        _db.SaveChanges();
        _auth.LogAudit("Cancel", "PurchaseOrder", order.Id, $"Cancelled purchase order {order.OrderNumber}");
        return RedirectToAction("Index");
    }
}
