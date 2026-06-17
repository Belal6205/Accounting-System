using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AccountingSystem.Models;

namespace AccountingSystem.Controllers;

public class SuppliersController : Controller
{
    private readonly AppDbContext _db;
    private readonly AuthHelper _auth;
    private readonly LanguageService _lang;

    public SuppliersController(AppDbContext db, AuthHelper auth, LanguageService lang)
    {
        _db = db;
        _auth = auth;
        _lang = lang;
    }

    public IActionResult Index(int page = 1, string? search = null)
    {
        if (!_auth.IsLoggedIn()) return RedirectToAction("Login", "Auth");
        ViewBag.Lang = _lang;

        var query = _db.Suppliers.AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(s => s.Name.Contains(search) || (s.Phone != null && s.Phone.Contains(search)) || (s.Email != null && s.Email.Contains(search)));

        var total = query.Count();
        var items = query.OrderByDescending(s => s.Id).Skip((page - 1) * 20).Take(20).ToList();

        return View(new PagedList<Supplier> { Items = items, Page = page, PageSize = 20, TotalCount = total, Search = search });
    }

    [HttpPost]
    public IActionResult Create(Supplier supplier)
    {
        if (!_auth.IsLoggedIn() || !_auth.HasPermission("Suppliers")) return Forbid();
        supplier.CreatedAt = DateTime.UtcNow;
        _db.Suppliers.Add(supplier);
        _db.SaveChanges();
        _auth.LogAudit("Create", "Supplier", supplier.Id, $"Created supplier {supplier.Name}");
        return RedirectToAction("Index");
    }

    [HttpPost]
    public IActionResult Edit(Supplier supplier)
    {
        if (!_auth.IsLoggedIn() || !_auth.HasPermission("Suppliers")) return Forbid();
        _db.Suppliers.Update(supplier);
        _db.SaveChanges();
        _auth.LogAudit("Edit", "Supplier", supplier.Id, $"Edited supplier {supplier.Name}");
        return RedirectToAction("Index");
    }

    [HttpPost]
    public IActionResult Delete(int id)
    {
        if (!_auth.IsLoggedIn() || !_auth.HasPermission("Suppliers")) return Forbid();
        var supplier = _db.Suppliers.Find(id);
        if (supplier != null) { _db.Suppliers.Remove(supplier); _db.SaveChanges(); _auth.LogAudit("Delete", "Supplier", id, $"Deleted supplier {supplier.Name}"); }
        return RedirectToAction("Index");
    }

    [HttpPost]
    public IActionResult BulkImport(IFormFile? file)
    {
        if (!_auth.IsLoggedIn() || !_auth.HasPermission("Suppliers")) return Forbid();
        if (file == null || file.Length == 0) return RedirectToAction("Index");
        using var reader = new StreamReader(file.OpenReadStream());
        string? line; int count = 0; bool first = true;
        while ((line = reader.ReadLine()) != null)
        {
            if (first) { first = false; continue; }
            var parts = line.Split(',');
            if (parts.Length < 1) continue;
            _db.Suppliers.Add(new Supplier { Name = parts[0].Trim(), Phone = parts.Length > 1 ? parts[1].Trim() : null, Email = parts.Length > 2 ? parts[2].Trim() : null, CreatedAt = DateTime.UtcNow });
            count++;
        }
        _db.SaveChanges();
        _auth.LogAudit("BulkImport", "Supplier", null, $"Imported {count} suppliers from CSV");
        return RedirectToAction("Index");
    }
}
