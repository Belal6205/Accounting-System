using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AccountingSystem.Models;

namespace AccountingSystem.Controllers;

public class UsersController : Controller
{
    private readonly AppDbContext _db;
    private readonly AuthHelper _auth;
    private readonly LanguageService _lang;

    public UsersController(AppDbContext db, AuthHelper auth, LanguageService lang)
    {
        _db = db;
        _auth = auth;
        _lang = lang;
    }

    public IActionResult Index()
    {
        if (!_auth.IsLoggedIn() || !_auth.IsHost()) return Forbid();
        ViewBag.Lang = _lang;
        var users = _db.Users.IgnoreQueryFilters().Include(u => u.Permission).ToList();
        return View(users);
    }

    public IActionResult Create()
    {
        if (!_auth.IsLoggedIn() || !_auth.IsHost()) return Forbid();
        ViewBag.Lang = _lang;
        return View();
    }

    [HttpPost]
    public IActionResult Create(User user, UserPermission permission)
    {
        if (!_auth.IsLoggedIn() || !_auth.IsHost()) return Forbid();

        if (_db.Users.IgnoreQueryFilters().Any(u => u.Email == user.Email))
        {
            ViewBag.Error = "Email already exists";
            return View(user);
        }

        var currentUser = _auth.GetCurrentUser();
        user.CompanyId = currentUser?.CompanyId ?? 0;
        user.Password = BCrypt.Net.BCrypt.HashPassword(user.Password);
        user.CreatedAt = DateTime.UtcNow;
        _db.Users.Add(user);
        _db.SaveChanges();

        permission.CompanyId = user.CompanyId;
        permission.UserId = user.Id;
        _db.UserPermissions.Add(permission);
        _db.SaveChanges();

        _auth.LogAudit("Create", "User", user.Id, $"Created user {user.Email}");
        return RedirectToAction("Index");
    }

    public IActionResult Edit(int id)
    {
        if (!_auth.IsLoggedIn() || !_auth.IsHost()) return Forbid();
        ViewBag.Lang = _lang;
        var user = _db.Users.IgnoreQueryFilters().Include(u => u.Permission).FirstOrDefault(u => u.Id == id);
        if (user == null) return NotFound();
        return View(user);
    }

    [HttpPost]
    public IActionResult Edit(User user, UserPermission permission)
    {
        if (!_auth.IsLoggedIn() || !_auth.IsHost()) return Forbid();

        var existing = _db.Users.IgnoreQueryFilters().Include(u => u.Permission).FirstOrDefault(u => u.Id == user.Id);
        if (existing == null) return NotFound();

        existing.Name = user.Name;
        existing.Email = user.Email;
        existing.Role = user.Role;
        existing.IsActive = user.IsActive;

        if (!string.IsNullOrEmpty(user.Password))
        {
            existing.Password = BCrypt.Net.BCrypt.HashPassword(user.Password);
        }

        if (existing.Permission != null)
        {
            existing.Permission.CanSales = permission.CanSales;
            existing.Permission.CanPurchases = permission.CanPurchases;
            existing.Permission.CanInventory = permission.CanInventory;
            existing.Permission.CanReports = permission.CanReports;
            existing.Permission.CanUsers = permission.CanUsers;
            existing.Permission.CanPrices = permission.CanPrices;
            existing.Permission.CanCustomers = permission.CanCustomers;
            existing.Permission.CanSuppliers = permission.CanSuppliers;
            existing.Permission.CanTreasury = permission.CanTreasury;
        }

        _db.SaveChanges();
        _auth.LogAudit("Edit", "User", user.Id, $"Edited user {user.Email}");
        return RedirectToAction("Index");
    }

    [HttpPost]
    public IActionResult Delete(int id)
    {
        if (!_auth.IsLoggedIn() || !_auth.IsHost()) return Forbid();
        var user = _db.Users.IgnoreQueryFilters().FirstOrDefault(u => u.Id == id);
        if (user != null && !user.IsHost)
        {
            _db.Users.Remove(user);
            _db.SaveChanges();
            _auth.LogAudit("Delete", "User", id, $"Deleted user {user.Email}");
        }
        return RedirectToAction("Index");
    }

    public IActionResult AuditLog()
    {
        if (!_auth.IsLoggedIn() || !_auth.IsHost()) return Forbid();
        ViewBag.Lang = _lang;
        var logs = _db.AuditLogs.OrderByDescending(l => l.Date).Take(100).ToList();
        var userIds = logs.Select(l => l.UserId).Distinct().ToList();
        var users = _db.Users.IgnoreQueryFilters().Where(u => userIds.Contains(u.Id)).ToDictionary(u => u.Id);
        ViewBag.UserMap = users;
        return View(logs);
    }
}
