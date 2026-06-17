using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AccountingSystem.Models;

namespace AccountingSystem.Controllers;

public class ReturnsController : Controller
{
    private readonly AppDbContext _db;
    private readonly AuthHelper _auth;
    private readonly LanguageService _lang;

    public ReturnsController(AppDbContext db, AuthHelper auth, LanguageService lang)
    {
        _db = db;
        _auth = auth;
        _lang = lang;
    }

    public IActionResult Index()
    {
        if (!_auth.IsLoggedIn() || !_auth.HasPermission("Sales") || !_auth.HasPermission("Purchases")) return Forbid();
        ViewBag.Lang = _lang;
        return View();
    }

    public IActionResult SaleReturns()
    {
        if (!_auth.IsLoggedIn() || !_auth.HasPermission("Sales")) return Forbid();
        ViewBag.Lang = _lang;
        var returns = _db.SaleReturns.Include(r => r.Sale).ThenInclude(s => s!.Customer).OrderByDescending(r => r.Date).ToList();
        return View(returns);
    }

    public IActionResult PurchaseReturns()
    {
        if (!_auth.IsLoggedIn() || !_auth.HasPermission("Purchases")) return Forbid();
        ViewBag.Lang = _lang;
        var returns = _db.PurchaseReturns.Include(r => r.Purchase).ThenInclude(p => p!.Supplier).OrderByDescending(r => r.Date).ToList();
        return View(returns);
    }

    public IActionResult CreateSaleReturn(int saleId)
    {
        if (!_auth.IsLoggedIn() || !_auth.HasPermission("Sales")) return Forbid();
        ViewBag.Lang = _lang;
        var sale = _db.Sales.Include(s => s.Items)!.ThenInclude(i => i.Product).FirstOrDefault(s => s.Id == saleId);
        if (sale == null) return NotFound();
        return View(sale);
    }

    [HttpPost]
    public IActionResult CreateSaleReturn(int saleId, List<int> productIds, List<decimal> quantities, string reason)
    {
        if (!_auth.IsLoggedIn() || !_auth.HasPermission("Sales")) return Forbid();

        var sale = _db.Sales.Include(s => s.Items).FirstOrDefault(s => s.Id == saleId);
        if (sale == null) return NotFound();

        var sr = new SaleReturn
        {
            SaleId = saleId,
            Date = DateTime.UtcNow,
            Reason = reason,
            UserId = _auth.GetCurrentUserId()!.Value,
            Total = 0
        };
        _db.SaleReturns.Add(sr);
        _db.SaveChanges();

        decimal total = 0;
        var warehouseId = sale.WarehouseId ?? _db.Warehouses.FirstOrDefault()?.Id ?? 0;

        for (int i = 0; i < productIds.Count; i++)
        {
            if (quantities[i] <= 0) continue;
            var saleItem = sale.Items!.FirstOrDefault(x => x.ProductId == productIds[i]);
            if (saleItem == null) continue;

            var itemTotal = quantities[i] * saleItem.Price;
            _db.SaleReturnItems.Add(new SaleReturnItem
            {
                SaleReturnId = sr.Id,
                ProductId = productIds[i],
                Quantity = quantities[i],
                Price = saleItem.Price,
                Total = itemTotal
            });

            var product = _db.Products.Find(productIds[i]);
            if (product != null)
            {
                product.CurrentStock += quantities[i]; // Return to stock

                // Update warehouse stock
                if (warehouseId > 0)
                {
                    var ws = _db.WarehouseStocks.FirstOrDefault(x => x.ProductId == productIds[i] && x.WarehouseId == warehouseId);
                    if (ws != null) ws.Quantity += quantities[i];
                    else _db.WarehouseStocks.Add(new WarehouseStock { ProductId = productIds[i], WarehouseId = warehouseId, Quantity = quantities[i] });
                }

                // Record stock movement
                _db.StockMovements.Add(new StockMovement
                {
                    ProductId = productIds[i],
                    ToWarehouseId = warehouseId > 0 ? warehouseId : null,
                    Type = "In",
                    Quantity = quantities[i],
                    Reference = "SaleReturn",
                    ReferenceId = sr.Id,
                    Date = DateTime.UtcNow,
                    UserId = sr.UserId,
                    Notes = $"Sale Return for Invoice #{sale.InvoiceNumber}"
                });
            }
            total += itemTotal;
        }

        sr.Total = total;
        
        // Auto-post refund to treasury if sale was paid
        if (total > 0 && sale.PaidAmount > 0)
        {
            var treasury = _db.Treasuries.FirstOrDefault();
            if (treasury != null)
            {
                _db.Transactions.Add(new Transaction
                {
                    TreasuryId = treasury.Id,
                    Type = "Expense",
                    Amount = total,
                    Description = $"Sale Return Refund #{sale.InvoiceNumber}",
                    Date = DateTime.UtcNow,
                    RelatedTo = "SaleReturn",
                    RelatedId = sr.Id,
                    IsAutomatic = true,
                    UserId = sr.UserId
                });
                treasury.Balance -= total;
            }
        }

        _db.SaveChanges();
        _auth.LogAudit("Create", "SaleReturn", sr.Id, $"Created sale return for invoice {sale.InvoiceNumber}");
        return RedirectToAction("SaleReturns");
    }

    public IActionResult CreatePurchaseReturn(int purchaseId)
    {
        if (!_auth.IsLoggedIn() || !_auth.HasPermission("Purchases")) return Forbid();
        ViewBag.Lang = _lang;
        var purchase = _db.Purchases.Include(p => p.Items)!.ThenInclude(i => i.Product).FirstOrDefault(p => p.Id == purchaseId);
        if (purchase == null) return NotFound();
        return View(purchase);
    }

    [HttpPost]
    public IActionResult CreatePurchaseReturn(int purchaseId, List<int> productIds, List<decimal> quantities, string reason)
    {
        if (!_auth.IsLoggedIn() || !_auth.HasPermission("Purchases")) return Forbid();

        var purchase = _db.Purchases.Include(p => p.Items).FirstOrDefault(p => p.Id == purchaseId);
        if (purchase == null) return NotFound();

        var pr = new PurchaseReturn
        {
            PurchaseId = purchaseId,
            Date = DateTime.UtcNow,
            Reason = reason,
            UserId = _auth.GetCurrentUserId()!.Value,
            Total = 0
        };
        _db.PurchaseReturns.Add(pr);
        _db.SaveChanges();

        decimal total = 0;
        var warehouseId = purchase.WarehouseId ?? _db.Warehouses.FirstOrDefault()?.Id ?? 0;

        for (int i = 0; i < productIds.Count; i++)
        {
            if (quantities[i] <= 0) continue;
            var purchaseItem = purchase.Items!.FirstOrDefault(x => x.ProductId == productIds[i]);
            if (purchaseItem == null) continue;

            var itemTotal = quantities[i] * purchaseItem.Price;
            _db.PurchaseReturnItems.Add(new PurchaseReturnItem
            {
                PurchaseReturnId = pr.Id,
                ProductId = productIds[i],
                Quantity = quantities[i],
                Price = purchaseItem.Price,
                Total = itemTotal
            });

            var product = _db.Products.Find(productIds[i]);
            if (product != null)
            {
                product.CurrentStock -= quantities[i]; // Remove from stock

                // Update warehouse stock
                if (warehouseId > 0)
                {
                    var ws = _db.WarehouseStocks.FirstOrDefault(x => x.ProductId == productIds[i] && x.WarehouseId == warehouseId);
                    if (ws != null) ws.Quantity -= quantities[i];
                }

                // Record stock movement
                _db.StockMovements.Add(new StockMovement
                {
                    ProductId = productIds[i],
                    FromWarehouseId = warehouseId > 0 ? warehouseId : null,
                    Type = "Out",
                    Quantity = quantities[i],
                    Reference = "PurchaseReturn",
                    ReferenceId = pr.Id,
                    Date = DateTime.UtcNow,
                    UserId = pr.UserId,
                    Notes = $"Purchase Return for Invoice #{purchase.InvoiceNumber}"
                });
            }
            total += itemTotal;
        }

        pr.Total = total;
        
        // Auto-post refund from supplier to treasury
        if (total > 0 && purchase.PaidAmount > 0)
        {
            var treasury = _db.Treasuries.FirstOrDefault();
            if (treasury != null)
            {
                _db.Transactions.Add(new Transaction
                {
                    TreasuryId = treasury.Id,
                    Type = "Income",
                    Amount = total,
                    Description = $"Purchase Return Refund #{purchase.InvoiceNumber}",
                    Date = DateTime.UtcNow,
                    RelatedTo = "PurchaseReturn",
                    RelatedId = pr.Id,
                    IsAutomatic = true,
                    UserId = pr.UserId
                });
                treasury.Balance += total;
            }
        }

        _db.SaveChanges();
        _auth.LogAudit("Create", "PurchaseReturn", pr.Id, $"Created purchase return for invoice {purchase.InvoiceNumber}");
        return RedirectToAction("PurchaseReturns");
    }
}
