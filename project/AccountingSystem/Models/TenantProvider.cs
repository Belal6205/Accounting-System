using Microsoft.AspNetCore.Http;

namespace AccountingSystem.Models;

public class TenantProvider
{
    private readonly IHttpContextAccessor _http;

    public TenantProvider(IHttpContextAccessor http)
    {
        _http = http;
    }

    public int TenantId => _http.HttpContext?.Session.GetInt32("CompanyId") ?? 0;
    public int? UserId => _http.HttpContext?.Session.GetInt32("UserId");
}
