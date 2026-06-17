using Microsoft.EntityFrameworkCore;

namespace AccountingSystem.Models;

public class AuthHelper
{
    private readonly AppDbContext _db;
    private readonly IHttpContextAccessor _http;
    private readonly TenantProvider _tenant;

    public AuthHelper(AppDbContext db, IHttpContextAccessor http, TenantProvider tenant)
    {
        _db = db;
        _http = http;
        _tenant = tenant;
    }

    public int? GetCurrentUserId() => _tenant.UserId;

    public User? GetCurrentUser()
    {
        var id = GetCurrentUserId();
        return id == null ? null : _db.Users.IgnoreQueryFilters().Include(u => u.Permission).FirstOrDefault(u => u.Id == id);
    }

    public bool IsLoggedIn() => GetCurrentUserId() != null;

    public bool IsHost()
    {
        var user = GetCurrentUser();
        return user?.IsHost == true;
    }

    public bool HasPermission(string permission)
    {
        var user = GetCurrentUser();
        if (user == null) return false;
        if (user.IsHost) return true;
        if (user.Permission == null) return false;

        return permission switch
        {
            "Sales" => user.Permission.CanSales,
            "Purchases" => user.Permission.CanPurchases,
            "Inventory" => user.Permission.CanInventory,
            "Reports" => user.Permission.CanReports,
            "Users" => user.Permission.CanUsers,
            "Prices" => user.Permission.CanPrices,
            "Customers" => user.Permission.CanCustomers,
            "Suppliers" => user.Permission.CanSuppliers,
            "Treasury" => user.Permission.CanTreasury,
            "Expenses" => user.Permission.CanExpenses,
            "Payments" => user.Permission.CanPayments,
            "Settings" => user.Permission.CanSettings,
            "AuditLog" => user.Permission.CanAuditLog,
            "Export" => user.Permission.CanExport,
            _ => false
        };
    }

    public void LogAudit(string action, string entity, int? entityId = null, string? details = null)
    {
        var user = GetCurrentUser();
        if (user == null) return;
        _db.AuditLogs.Add(new AuditLog
        {
            UserId = user.Id,
            Action = action,
            Entity = entity,
            EntityId = entityId,
            Details = details,
            Date = DateTime.UtcNow,
            IpAddress = _http.HttpContext?.Connection.RemoteIpAddress?.ToString(),
            CompanyId = _tenant.TenantId > 0 ? _tenant.TenantId : null
        });
        _db.SaveChanges();
    }
}
