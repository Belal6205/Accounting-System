using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AccountingSystem.Models;

namespace AccountingSystem.Controllers;

public class ProductsController : Controller
{
    private readonly AppDbContext _db;
    private readonly AuthHelper _auth;
    private readonly LanguageService _lang;

    public ProductsController(AppDbContext db, AuthHelper auth, LanguageService lang)
    {
        _db = db;
        _auth = auth;
        _lang = lang;
    }

    public IActionResult Index(int page = 1, string? search = null)
    {
        if (!_auth.IsLoggedIn()) return RedirectToAction("Login", "Auth");
        if (!_auth.HasPermission("Inventory")) return Forbid();
        ViewBag.Lang = _lang;

        var query = _db.Products.Include(p => p.Category).AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(p => p.Name.Contains(search) || p.NameAr.Contains(search) || (p.Barcode != null && p.Barcode.Contains(search)));

        var total = query.Count();
        var items = query.OrderByDescending(p => p.Id).Skip((page - 1) * 20).Take(20).ToList();

        return View(new PagedList<Product> { Items = items, Page = page, PageSize = 20, TotalCount = total, Search = search });
    }

    public IActionResult Create()
    {
        if (!_auth.IsLoggedIn() || !_auth.HasPermission("Inventory")) return Forbid();
        ViewBag.Lang = _lang;
        ViewBag.Categories = _db.Categories.ToList();
        return View();
    }

    [HttpPost]
    public IActionResult Create(Product product, IFormFile? imageFile)
    {
        if (!_auth.IsLoggedIn() || !_auth.HasPermission("Inventory")) return Forbid();
        if (imageFile != null && imageFile.Length > 0)
        {
            var uploadsDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "products");
            Directory.CreateDirectory(uploadsDir);
            var fileName = $"{DateTime.Now:yyyyMMddHHmmss}_{imageFile.FileName}";
            using var stream = new FileStream(Path.Combine(uploadsDir, fileName), FileMode.Create);
            imageFile.CopyTo(stream);
            product.Image = $"/uploads/products/{fileName}";
        }
        product.CreatedAt = DateTime.UtcNow;
        _db.Products.Add(product);
        _db.SaveChanges();
        _auth.LogAudit("Create", "Product", product.Id, $"Created product {product.Name}");
        return RedirectToAction("Index");
    }

    public IActionResult Edit(int id)
    {
        if (!_auth.IsLoggedIn() || !_auth.HasPermission("Inventory")) return Forbid();
        ViewBag.Lang = _lang;
        ViewBag.Categories = _db.Categories.ToList();
        var product = _db.Products.Find(id);
        if (product == null) return NotFound();
        return View(product);
    }

    [HttpPost]
    public IActionResult Edit(Product product, IFormFile? imageFile)
    {
        if (!_auth.IsLoggedIn() || !_auth.HasPermission("Inventory")) return Forbid();
        var existing = _db.Products.AsNoTracking().FirstOrDefault(p => p.Id == product.Id);
        if (existing != null && string.IsNullOrEmpty(product.Image)) product.Image = existing.Image;
        if (imageFile != null && imageFile.Length > 0)
        {
            var uploadsDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "products");
            Directory.CreateDirectory(uploadsDir);
            var fileName = $"{DateTime.Now:yyyyMMddHHmmss}_{imageFile.FileName}";
            using var stream = new FileStream(Path.Combine(uploadsDir, fileName), FileMode.Create);
            imageFile.CopyTo(stream);
            product.Image = $"/uploads/products/{fileName}";
        }
        _db.Products.Update(product);
        _db.SaveChanges();
        _auth.LogAudit("Edit", "Product", product.Id, $"Edited product {product.Name}");
        return RedirectToAction("Index");
    }

    [HttpPost]
    public IActionResult Delete(int id)
    {
        if (!_auth.IsLoggedIn() || !_auth.HasPermission("Inventory")) return Forbid();
        var product = _db.Products.Find(id);
        if (product != null) { _db.Products.Remove(product); _db.SaveChanges(); _auth.LogAudit("Delete", "Product", id, $"Deleted product {product.Name}"); }
        return RedirectToAction("Index");
    }

    [HttpPost]
    public IActionResult BulkImport(IFormFile? file)
    {
        if (!_auth.IsLoggedIn() || !_auth.HasPermission("Inventory")) return Forbid();
        if (file == null || file.Length == 0) return RedirectToAction("Index");
        ViewBag.Lang = _lang;

        using var reader = new StreamReader(file.OpenReadStream());
        string? line;
        int count = 0;
        bool first = true;
        while ((line = reader.ReadLine()) != null)
        {
            if (first) { first = false; continue; }
            var parts = line.Split(',');
            if (parts.Length < 3) continue;
            var cat = _db.Categories.FirstOrDefault(c => c.Name == parts[2].Trim()) ?? _db.Categories.FirstOrDefault();
            _db.Products.Add(new Product
            {
                Name = parts[0].Trim(), NameAr = parts[0].Trim(),
                Barcode = parts.Length > 3 ? parts[3].Trim() : null,
                CategoryId = cat?.Id ?? 0, SellingPrice = decimal.TryParse(parts.Length > 4 ? parts[4] : "0", out var sp) ? sp : 0,
                CostPrice = decimal.TryParse(parts.Length > 5 ? parts[5] : "0", out var cp) ? cp : 0,
                CurrentStock = decimal.TryParse(parts.Length > 6 ? parts[6] : "0", out var st) ? st : 0, LowStockAlert = 5,
                Unit = "piece", CreatedAt = DateTime.UtcNow
            });
            count++;
        }
        _db.SaveChanges();
        _auth.LogAudit("BulkImport", "Product", null, $"Imported {count} products from CSV");
        return RedirectToAction("Index");
    }

    public IActionResult GetProduct(string barcode)
    {
        var product = _db.Products.Include(p => p.Category).FirstOrDefault(p => p.Barcode == barcode || p.Name.Contains(barcode) || p.NameAr.Contains(barcode) || p.SerialNumber == barcode);
        if (product == null) return Json(new { success = false });
        return Json(new { success = true, id = product.Id, name = product.Name, nameAr = product.NameAr, price = product.SellingPrice, cost = product.CostPrice, stock = product.CurrentStock, barcode = product.Barcode });
    }
}
