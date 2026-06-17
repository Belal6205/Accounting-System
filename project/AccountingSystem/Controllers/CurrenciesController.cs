using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AccountingSystem.Models;

namespace AccountingSystem.Controllers;

public class CurrenciesController : Controller
{
    private readonly AppDbContext _db;
    private readonly AuthHelper _auth;
    private readonly LanguageService _lang;

    public CurrenciesController(AppDbContext db, AuthHelper auth, LanguageService lang)
    {
        _db = db;
        _auth = auth;
        _lang = lang;
    }

    public IActionResult Index()
    {
        if (!_auth.IsLoggedIn()) return Forbid();
        ViewBag.Lang = _lang;
        return View(_db.Currencies.ToList());
    }

    [HttpPost]
    public IActionResult Create(Currency currency)
    {
        if (!_auth.IsLoggedIn() || !_auth.IsHost()) return Forbid();
        if (currency.IsDefault)
        {
            foreach (var c in _db.Currencies) c.IsDefault = false;
        }
        _db.Currencies.Add(currency);
        _db.SaveChanges();
        return RedirectToAction("Index");
    }

    [HttpPost]
    public IActionResult Edit(Currency currency)
    {
        if (!_auth.IsLoggedIn() || !_auth.IsHost()) return Forbid();
        if (currency.IsDefault)
        {
            foreach (var c in _db.Currencies.Where(c => c.Id != currency.Id)) c.IsDefault = false;
        }
        _db.Currencies.Update(currency);
        _db.SaveChanges();
        return RedirectToAction("Index");
    }

    [HttpPost]
    public IActionResult Delete(int id)
    {
        if (!_auth.IsLoggedIn() || !_auth.IsHost()) return Forbid();
        var c = _db.Currencies.Find(id);
        if (c != null) { _db.Currencies.Remove(c); _db.SaveChanges(); }
        return RedirectToAction("Index");
    }

    public IActionResult GetRates()
    {
        return Json(_db.Currencies.Where(c => c.IsActive).Select(c => new { c.Id, c.Code, c.Name, c.NameAr, c.Symbol, c.ExchangeRate, c.IsDefault }));
    }
}
