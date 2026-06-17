using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AccountingSystem.Models;

namespace AccountingSystem.Controllers;

public class NotificationsController : Controller
{
    private readonly AppDbContext _db;
    private readonly AuthHelper _auth;
    private readonly LanguageService _lang;

    public NotificationsController(AppDbContext db, AuthHelper auth, LanguageService lang)
    {
        _db = db;
        _auth = auth;
        _lang = lang;
    }

    public IActionResult GetNotifications()
    {
        if (!_auth.IsLoggedIn()) return Json(new List<object>());
        var userId = _auth.GetCurrentUserId();
        var notifs = _db.Notifications
            .Where(n => n.IsGlobal || n.UserId == userId)
            .Where(n => !n.IsRead)
            .OrderByDescending(n => n.CreatedAt)
            .Take(20)
            .ToList();
        var lang = _lang.GetCurrentLanguage();
        return Json(notifs.Select(n => new {
            n.Id, n.Type,
            title = lang == "ar" ? n.TitleAr : n.Title,
            message = lang == "ar" ? n.MessageAr : n.Message,
            n.Link, n.CreatedAt
        }));
    }

    [HttpPost]
    public IActionResult MarkRead(int id)
    {
        var n = _db.Notifications.Find(id);
        if (n != null) { n.IsRead = true; _db.SaveChanges(); }
        return Ok();
    }

    [HttpPost]
    public IActionResult MarkAllRead()
    {
        var userId = _auth.GetCurrentUserId();
        var unread = _db.Notifications.Where(n => n.UserId == userId && !n.IsRead);
        foreach (var n in unread) n.IsRead = true;
        _db.SaveChanges();
        return Ok();
    }

    public IActionResult Count()
    {
        if (!_auth.IsLoggedIn()) return Json(0);
        var userId = _auth.GetCurrentUserId();
        var count = _db.Notifications.Count(n => (n.IsGlobal || n.UserId == userId) && !n.IsRead);
        return Json(count);
    }

    public static void Create(AppDbContext db, string type, string title, string titleAr, string message, string messageAr, string? link = null, int? userId = null, bool isGlobal = false)
    {
        db.Notifications.Add(new Notification
        {
            Type = type, Title = title, TitleAr = titleAr,
            Message = message, MessageAr = messageAr,
            Link = link, UserId = userId, IsGlobal = isGlobal,
            CreatedAt = DateTime.UtcNow
        });
        db.SaveChanges();
    }
}
