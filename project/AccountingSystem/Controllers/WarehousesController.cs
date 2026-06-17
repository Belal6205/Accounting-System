using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AccountingSystem.Models;

namespace AccountingSystem.Controllers;

public class WarehousesController : Controller
{
    private readonly AppDbContext _db;
    private readonly AuthHelper _auth;
    private readonly LanguageService _lang;

    public WarehousesController(AppDbContext db, AuthHelper auth, LanguageService lang)
    {
        _db = db;
        _auth = auth;
        _lang = lang;
    }

    public IActionResult Index()
    {
        if (!_auth.IsLoggedIn() || !_auth.HasPermission("Inventory")) return Forbid();
        ViewBag.Lang = _lang;
        var warehouses = _db.Warehouses.ToList();
        // Get stock counts per warehouse
        var stockCounts = _db.WarehouseStocks
            .GroupBy(ws => ws.WarehouseId)
            .Select(g => new { WarehouseId = g.Key, TotalItems = g.Count(), TotalQty = g.Sum(x => x.Quantity) })
            .ToDictionary(x => x.WarehouseId);
        ViewBag.StockCounts = stockCounts;
        return View(warehouses);
    }

    [HttpPost]
    public IActionResult Create(Warehouse w)
    {
        if (!_auth.IsLoggedIn() || !_auth.HasPermission("Inventory")) return Forbid();
        _db.Warehouses.Add(w);
        _db.SaveChanges();
        return RedirectToAction("Index");
    }

    [HttpPost]
    public IActionResult Edit(Warehouse w)
    {
        if (!_auth.IsLoggedIn() || !_auth.HasPermission("Inventory")) return Forbid();
        _db.Warehouses.Update(w);
        _db.SaveChanges();
        return RedirectToAction("Index");
    }

    [HttpPost]
    public IActionResult Delete(int id)
    {
        if (!_auth.IsLoggedIn() || !_auth.HasPermission("Inventory")) return Forbid();
        var w = _db.Warehouses.Find(id);
        if (w != null && !_db.Products.Any(p => p.DefaultWarehouseId == id))
        {
            _db.Warehouses.Remove(w); _db.SaveChanges();
        }
        return RedirectToAction("Index");
    }

    public IActionResult Transfer()
    {
        if (!_auth.IsLoggedIn() || !_auth.HasPermission("Inventory")) return Forbid();
        ViewBag.Lang = _lang;
        ViewBag.Warehouses = _db.Warehouses.Where(w => w.IsActive).ToList();
        ViewBag.Products = _db.Products.Where(p => p.CurrentStock > 0).ToList();
        return View();
    }

    [HttpPost]
    public IActionResult CreateTransfer(int fromWarehouseId, int toWarehouseId, List<int> productIds, List<decimal> quantities)
    {
        if (!_auth.IsLoggedIn() || !_auth.HasPermission("Inventory")) return Forbid();
        var userId = _auth.GetCurrentUserId()!.Value;
        for (int i = 0; i < productIds.Count; i++)
        {
            var product = _db.Products.Find(productIds[i]);
            if (product == null) continue;
            var qty = quantities[i];

            // Update source warehouse stock
            var fromStock = _db.WarehouseStocks.FirstOrDefault(x => x.ProductId == productIds[i] && x.WarehouseId == fromWarehouseId);
            if (fromStock != null)
            {
                fromStock.Quantity -= qty;
            }

            // Update destination warehouse stock
            var toStock = _db.WarehouseStocks.FirstOrDefault(x => x.ProductId == productIds[i] && x.WarehouseId == toWarehouseId);
            if (toStock != null)
            {
                toStock.Quantity += qty;
            }
            else
            {
                _db.WarehouseStocks.Add(new WarehouseStock
                {
                    ProductId = productIds[i],
                    WarehouseId = toWarehouseId,
                    Quantity = qty
                });
            }

            // Record stock movement
            _db.StockMovements.Add(new StockMovement
            {
                ProductId = productIds[i],
                FromWarehouseId = fromWarehouseId,
                ToWarehouseId = toWarehouseId,
                Type = "Transfer",
                Quantity = qty,
                Reference = "Transfer",
                Date = DateTime.UtcNow,
                UserId = userId,
                Notes = $"Transfer from WH#{fromWarehouseId} to WH#{toWarehouseId}"
            });
        }
        _db.SaveChanges();
        _auth.LogAudit("Create", "Transfer", null, $"Stock transfer from WH#{fromWarehouseId} to WH#{toWarehouseId}");
        return RedirectToAction("Index");
    }

    public IActionResult Movements()
    {
        if (!_auth.IsLoggedIn() || !_auth.HasPermission("Inventory")) return Forbid();
        ViewBag.Lang = _lang;
        var movements = _db.StockMovements
            .Include(m => m.Product)
            .Include(m => m.FromWarehouse)
            .Include(m => m.ToWarehouse)
            .Include(m => m.User)
            .OrderByDescending(m => m.Date)
            .Take(100)
            .ToList();
        return View(movements);
    }

    public IActionResult ProductCard(int id)
    {
        if (!_auth.IsLoggedIn() || !_auth.HasPermission("Inventory")) return Forbid();
        ViewBag.Lang = _lang;

        var product = _db.Products.Include(p => p.Category).FirstOrDefault(p => p.Id == id);
        if (product == null) return NotFound();

        var movements = _db.StockMovements
            .Include(m => m.FromWarehouse)
            .Include(m => m.ToWarehouse)
            .Include(m => m.User)
            .Where(m => m.ProductId == id)
            .OrderByDescending(m => m.Date)
            .ToList();

        var warehouseStocks = _db.WarehouseStocks
            .Include(ws => ws.Warehouse)
            .Where(ws => ws.ProductId == id)
            .ToList();

        ViewBag.Product = product;
        ViewBag.Movements = movements;
        ViewBag.WarehouseStocks = warehouseStocks;

        return View();
    }

    [HttpGet]
    public IActionResult GetWarehouseStock(int productId, int warehouseId)
    {
        var ws = _db.WarehouseStocks.FirstOrDefault(x => x.ProductId == productId && x.WarehouseId == warehouseId);
        return Json(new { quantity = ws?.Quantity ?? 0 });
    }
}
