using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AccountingSystem.Models;
using System.Text.Json;

namespace AccountingSystem.Controllers;

public class SettingsController : Controller
{
    private readonly AppDbContext _db;
    private readonly AuthHelper _auth;
    private readonly LanguageService _lang;

    public SettingsController(AppDbContext db, AuthHelper auth, LanguageService lang)
    {
        _db = db;
        _auth = auth;
        _lang = lang;
    }

    public IActionResult Index()
    {
        if (!_auth.IsLoggedIn() || !_auth.IsHost()) return Forbid();
        ViewBag.Lang = _lang;
        var company = _db.Companies.IgnoreQueryFilters().FirstOrDefault() ?? new Company();
        var backup = _db.BackupSettings.FirstOrDefault() ?? new BackupSetting();
        var costMethod = _db.CostMethodSettings.FirstOrDefault() ?? new CostMethodSetting { Method = "Average" };
        ViewBag.Company = company;
        ViewBag.Backup = backup;
        ViewBag.CostMethod = costMethod;
        return View();
    }

    [HttpPost]
    public IActionResult SaveCompany(Company company)
    {
        if (!_auth.IsLoggedIn() || !_auth.IsHost()) return Forbid();
        var existing = _db.Companies.IgnoreQueryFilters().FirstOrDefault();
        if (existing == null)
        {
            company.IsActive = true;
            _db.Companies.Add(company);
        }
        else
        {
            existing.Name = company.Name;
            existing.NameAr = company.NameAr;
            existing.Address = company.Address;
            existing.Phone = company.Phone;
            existing.Email = company.Email;
            existing.TaxNumber = company.TaxNumber;
            existing.Currency = company.Currency;
            existing.CurrencyAr = company.CurrencyAr;
        }
        _db.SaveChanges();
        _auth.LogAudit("Edit", "Company", null, "Updated company info");
        return RedirectToAction("Index");
    }

    [HttpPost]
    public IActionResult SaveBackup(BackupSetting backup)
    {
        if (!_auth.IsLoggedIn() || !_auth.IsHost()) return Forbid();
        var existing = _db.BackupSettings.FirstOrDefault();
        if (existing == null)
        {
            _db.BackupSettings.Add(backup);
        }
        else
        {
            existing.AutoBackup = backup.AutoBackup;
            existing.Frequency = backup.Frequency;
            existing.BackupPath = backup.BackupPath;
        }
        _db.SaveChanges();
        return RedirectToAction("Index");
    }

    [HttpPost]
    public IActionResult SaveCostMethod(string method)
    {
        if (!_auth.IsLoggedIn() || !_auth.IsHost()) return Forbid();
        var existing = _db.CostMethodSettings.FirstOrDefault();
        if (existing == null)
        {
            _db.CostMethodSettings.Add(new CostMethodSetting { Method = method });
        }
        else
        {
            existing.Method = method;
        }
        _db.SaveChanges();
        _auth.LogAudit("Edit", "CostMethod", null, $"Changed cost method to {method}");
        return RedirectToAction("Index");
    }

    [HttpPost]
    public IActionResult CreateBackup()
    {
        if (!_auth.IsLoggedIn() || !_auth.IsHost()) return Forbid();

        var backupDir = Path.Combine(Directory.GetCurrentDirectory(), "Backups");
        Directory.CreateDirectory(backupDir);
        var fileName = $"backup_{DateTime.Now:yyyyMMdd_HHmmss}.db";
        var sourceFile = Path.Combine(Directory.GetCurrentDirectory(), "AccountingSystem.db");
        var destFile = Path.Combine(backupDir, fileName);

        if (System.IO.File.Exists(sourceFile))
        {
            System.IO.File.Copy(sourceFile, destFile, true);
            var setting = _db.BackupSettings.FirstOrDefault();
            if (setting != null) setting.LastBackup = DateTime.UtcNow;
            _db.SaveChanges();
            _auth.LogAudit("Backup", "System", null, $"Created backup {fileName}");
            TempData["Success"] = $"Backup created: {fileName}";
        }

        return RedirectToAction("Index");
    }

    public IActionResult ListBackups()
    {
        if (!_auth.IsLoggedIn() || !_auth.IsHost()) return Forbid();
        var backupDir = Path.Combine(Directory.GetCurrentDirectory(), "Backups");
        Directory.CreateDirectory(backupDir);
        var files = Directory.GetFiles(backupDir, "*.db")
            .Select(f => new FileInfo(f))
            .OrderByDescending(f => f.LastWriteTime)
            .Select(f => new { Name = f.Name, Size = $"{f.Length / 1024} KB", Date = f.LastWriteTime.ToString("yyyy-MM-dd HH:mm") })
            .ToList();
        return Json(files);
    }

    [HttpPost]
    public IActionResult RestoreBackup(string fileName)
    {
        if (!_auth.IsLoggedIn() || !_auth.IsHost()) return Forbid();
        var backupFile = Path.Combine(Directory.GetCurrentDirectory(), "Backups", fileName);
        var sourceFile = Path.Combine(Directory.GetCurrentDirectory(), "AccountingSystem.db");

        if (System.IO.File.Exists(backupFile))
        {
            System.IO.File.Copy(backupFile, sourceFile, true);
            _auth.LogAudit("Restore", "System", null, $"Restored backup {fileName}");
            TempData["Success"] = "Backup restored successfully";
        }

        return RedirectToAction("Index");
    }
}
