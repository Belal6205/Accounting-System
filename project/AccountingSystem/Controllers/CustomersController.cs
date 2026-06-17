using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AccountingSystem.Models;

namespace AccountingSystem.Controllers;

public class CustomersController : Controller
{
    private readonly AppDbContext _db;
    private readonly AuthHelper _auth;
    private readonly LanguageService _lang;

    public CustomersController(AppDbContext db, AuthHelper auth, LanguageService lang)
    {
        _db = db;
        _auth = auth;
        _lang = lang;
    }

    public IActionResult Index(int page = 1, string? search = null)
    {
        if (!_auth.IsLoggedIn()) return RedirectToAction("Login", "Auth");
        ViewBag.Lang = _lang;

        var query = _db.Customers.AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(c => c.Name.Contains(search) || (c.Phone != null && c.Phone.Contains(search)) || (c.Email != null && c.Email.Contains(search)));

        var total = query.Count();
        var items = query.OrderByDescending(c => c.Id).Skip((page - 1) * 20).Take(20).ToList();

        return View(new PagedList<Customer> { Items = items, Page = page, PageSize = 20, TotalCount = total, Search = search });
    }

    [HttpPost]
    public IActionResult Create(Customer customer)
    {
        if (!_auth.IsLoggedIn() || !_auth.HasPermission("Customers")) return Forbid();
        customer.CreatedAt = DateTime.UtcNow;
        _db.Customers.Add(customer);
        _db.SaveChanges();
        _auth.LogAudit("Create", "Customer", customer.Id, $"Created customer {customer.Name}");
        return RedirectToAction("Index");
    }

    [HttpPost]
    public IActionResult Edit(Customer customer)
    {
        if (!_auth.IsLoggedIn() || !_auth.HasPermission("Customers")) return Forbid();
        _db.Customers.Update(customer);
        _db.SaveChanges();
        _auth.LogAudit("Edit", "Customer", customer.Id, $"Edited customer {customer.Name}");
        return RedirectToAction("Index");
    }

    [HttpPost]
    public IActionResult Delete(int id)
    {
        if (!_auth.IsLoggedIn() || !_auth.HasPermission("Customers")) return Forbid();
        var customer = _db.Customers.Find(id);
        if (customer != null) { _db.Customers.Remove(customer); _db.SaveChanges(); _auth.LogAudit("Delete", "Customer", id, $"Deleted customer {customer.Name}"); }
        return RedirectToAction("Index");
    }

    [HttpPost]
    public IActionResult BulkImport(IFormFile? file)
    {
        if (!_auth.IsLoggedIn() || !_auth.HasPermission("Customers")) return Forbid();
        if (file == null || file.Length == 0) return RedirectToAction("Index");
        using var reader = new StreamReader(file.OpenReadStream());
        string? line; int count = 0; bool first = true;
        while ((line = reader.ReadLine()) != null)
        {
            if (first) { first = false; continue; }
            var parts = line.Split(',');
            if (parts.Length < 1) continue;
            _db.Customers.Add(new Customer { Name = parts[0].Trim(), Phone = parts.Length > 1 ? parts[1].Trim() : null, Email = parts.Length > 2 ? parts[2].Trim() : null, CreatedAt = DateTime.UtcNow });
            count++;
        }
        _db.SaveChanges();
        _auth.LogAudit("BulkImport", "Customer", null, $"Imported {count} customers from CSV");
        return RedirectToAction("Index");
    }

    public IActionResult GetCustomer(int id)
    {
        var c = _db.Customers.Find(id);
        if (c == null) return Json(new { success = false });
        return Json(new { success = true, id = c.Id, name = c.Name, phone = c.Phone, address = c.Address });
    }
}
