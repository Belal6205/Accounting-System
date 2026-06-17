using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AccountingSystem.Models;

namespace AccountingSystem.Controllers;

public class CategoriesController : Controller
{
    private readonly AppDbContext _db;
    private readonly AuthHelper _auth;
    private readonly LanguageService _lang;

    public CategoriesController(AppDbContext db, AuthHelper auth, LanguageService lang)
    {
        _db = db;
        _auth = auth;
        _lang = lang;
    }

    public IActionResult Index()
    {
        if (!_auth.IsLoggedIn() || !_auth.HasPermission("Inventory")) return Forbid();
        ViewBag.Lang = _lang;
        return View(_db.Categories.ToList());
    }

    [HttpPost]
    public IActionResult Create(Category category)
    {
        if (!_auth.IsLoggedIn() || !_auth.HasPermission("Inventory")) return Forbid();
        _db.Categories.Add(category);
        _db.SaveChanges();
        return RedirectToAction("Index");
    }

    [HttpPost]
    public IActionResult Edit(Category category)
    {
        if (!_auth.IsLoggedIn() || !_auth.HasPermission("Inventory")) return Forbid();
        _db.Categories.Update(category);
        _db.SaveChanges();
        return RedirectToAction("Index");
    }

    [HttpPost]
    public IActionResult Delete(int id)
    {
        if (!_auth.IsLoggedIn() || !_auth.HasPermission("Inventory")) return Forbid();
        var cat = _db.Categories.Find(id);
        if (cat != null)
        {
            if (_db.Products.Any(p => p.CategoryId == id))
            {
                TempData["Error"] = "Cannot delete category with products";
                return RedirectToAction("Index");
            }
            _db.Categories.Remove(cat);
            _db.SaveChanges();
        }
        return RedirectToAction("Index");
    }
}
