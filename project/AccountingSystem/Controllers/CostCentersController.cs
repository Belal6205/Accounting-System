using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AccountingSystem.Models;

namespace AccountingSystem.Controllers;

public class CostCentersController : Controller
{
    private readonly AppDbContext _db;
    private readonly AuthHelper _auth;
    private readonly LanguageService _lang;

    public CostCentersController(AppDbContext db, AuthHelper auth, LanguageService lang)
    {
        _db = db;
        _auth = auth;
        _lang = lang;
    }

    public IActionResult Index()
    {
        if (!_auth.IsLoggedIn() || !_auth.IsHost()) return Forbid();
        ViewBag.Lang = _lang;
        return View(_db.CostCenters.ToList());
    }

    [HttpPost]
    public IActionResult Create(CostCenter cc)
    {
        if (!_auth.IsLoggedIn() || !_auth.IsHost()) return Forbid();
        _db.CostCenters.Add(cc);
        _db.SaveChanges();
        return RedirectToAction("Index");
    }

    [HttpPost]
    public IActionResult Edit(CostCenter cc)
    {
        if (!_auth.IsLoggedIn() || !_auth.IsHost()) return Forbid();
        _db.CostCenters.Update(cc);
        _db.SaveChanges();
        return RedirectToAction("Index");
    }

    [HttpPost]
    public IActionResult Delete(int id)
    {
        if (!_auth.IsLoggedIn() || !_auth.IsHost()) return Forbid();
        var cc = _db.CostCenters.Find(id);
        if (cc != null) { _db.CostCenters.Remove(cc); _db.SaveChanges(); }
        return RedirectToAction("Index");
    }
}
