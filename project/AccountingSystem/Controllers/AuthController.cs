using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AccountingSystem.Models;

namespace AccountingSystem.Controllers;

public class AuthController : Controller
{
    private readonly AppDbContext _db;
    private readonly AuthHelper _auth;
    private readonly LanguageService _lang;

    public AuthController(AppDbContext db, AuthHelper auth, LanguageService lang)
    {
        _db = db;
        _auth = auth;
        _lang = lang;
    }

    [HttpGet]
    public IActionResult Login()
    {
        if (_auth.IsLoggedIn()) return RedirectToAction("Index", "Home");
        return View();
    }

    [HttpPost]
    public IActionResult Login(string email, string password)
    {
        var user = _db.Users.IgnoreQueryFilters().FirstOrDefault(u => u.Email == email && u.IsActive);
        if (user == null || !BCrypt.Net.BCrypt.Verify(password, user.Password))
        {
            ViewBag.Error = _lang.Get("Email") + " " + _lang.Get("Password") + " " + "Error";
            return View();
        }

        HttpContext.Session.SetInt32("UserId", user.Id);
        HttpContext.Session.SetInt32("CompanyId", user.CompanyId);
        HttpContext.Session.SetString("UserName", user.Name);
        HttpContext.Session.SetString("UserRole", user.Role);

        _auth.LogAudit("Login", "User", user.Id, $"User {user.Email} logged in");
        return RedirectToAction("Index", "Home");
    }

    public IActionResult Logout()
    {
        _auth.LogAudit("Logout", "User", _auth.GetCurrentUserId());
        HttpContext.Session.Clear();
        return RedirectToAction("Login");
    }

    [HttpGet]
    public IActionResult ChangePassword()
    {
        if (!_auth.IsLoggedIn()) return RedirectToAction("Login");
        return View();
    }

    [HttpPost]
    public IActionResult ChangePassword(string currentPassword, string newPassword, string confirmPassword)
    {
        if (!_auth.IsLoggedIn()) return RedirectToAction("Login");
        var user = _auth.GetCurrentUser();
        if (user == null) return RedirectToAction("Login");

        if (!BCrypt.Net.BCrypt.Verify(currentPassword, user.Password))
        {
            ViewBag.Error = "Current password is incorrect";
            return View();
        }

        if (newPassword != confirmPassword)
        {
            ViewBag.Error = "Passwords do not match";
            return View();
        }

        user.Password = BCrypt.Net.BCrypt.HashPassword(newPassword);
        _db.SaveChanges();
        _auth.LogAudit("ChangePassword", "User", user.Id);
        ViewBag.Success = "Password changed successfully";
        return View();
    }
    [HttpGet]
    public IActionResult Register()
    {
        return View();
    }

    [HttpPost]
    public IActionResult Register(string email, string password, string confirmPassword)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            ViewBag.Error = "Email and password are required";
            return View();
        }
        if (password != confirmPassword)
        {
            ViewBag.Error = "Passwords do not match";
            return View();
        }
        if (_db.Users.Any(u => u.Email == email))
        {
            ViewBag.Error = "Email already registered";
            return View();
        }
        var company = new Company
        {
            Name = email + "'s Company",
            NameAr = "شركة " + email,
            Currency = "EGP",
            CurrencyAr = "جنيه",
            IsActive = true
        };
        _db.Companies.Add(company);
        _db.SaveChanges();

        var newUser = new User
        {
            CompanyId = company.Id,
            Email = email,
            Password = BCrypt.Net.BCrypt.HashPassword(password),
            Name = email,
            Role = "Admin",
            IsActive = true
        };
        _db.Users.Add(newUser);
        _db.SaveChanges();

        _db.UserPermissions.Add(new UserPermission
        {
            CompanyId = company.Id,
            UserId = newUser.Id,
            CanSales = true, CanPurchases = true, CanInventory = true,
            CanReports = true, CanUsers = true, CanPrices = true,
            CanCustomers = true, CanSuppliers = true, CanTreasury = true,
            CanExpenses = true, CanPayments = true, CanSettings = true,
            CanAuditLog = true, CanExport = true
        });

        _db.Treasuries.Add(new Treasury { CompanyId = company.Id, Name = "Main Treasury", NameAr = "الخزينة الرئيسية", Balance = 0 });
        _db.Warehouses.Add(new Warehouse { CompanyId = company.Id, Name = "Main Warehouse", NameAr = "المخزن الرئيسي", Location = "HQ", IsActive = true });
        _db.CostMethodSettings.Add(new CostMethodSetting { CompanyId = company.Id, Method = "Average" });
        _db.SaveChanges();

        _auth.LogAudit("Register", "User", newUser.Id, $"Company {company.Id} created");
        return RedirectToAction("Login");
    }

    [HttpGet]
    public IActionResult ForgotPassword()
    {
        return View();
    }

    [HttpPost]
    public IActionResult ForgotPassword(string email)
    {
        var user = _db.Users.IgnoreQueryFilters().FirstOrDefault(u => u.Email == email && u.IsActive);
        if (user == null)
        {
            ViewBag.Error = "Email not found or inactive";
            return View();
        }

        // Generate a random temporary password
        var tempPassword = Guid.NewGuid().ToString().Substring(0, 8);
        user.Password = BCrypt.Net.BCrypt.HashPassword(tempPassword);
        _db.SaveChanges();

        _auth.LogAudit("PasswordReset", "User", user.Id, "Password reset via Forgot Password");
        ViewBag.Success = "Password has been reset. Your temporary password is: " + tempPassword + " . Please log in and change it immediately.";
        return View();
    }
}
