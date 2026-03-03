using System.Security.Claims;

namespace SaaS.Api.Infrastructure.Security;

public class TenantProvider : ITenantProvider
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public TenantProvider(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public Guid? CompanyId =>
        GetGuidClaim("companyId");

    public Guid? UserId =>
        GetGuidClaim(ClaimTypes.NameIdentifier);

    public string? Role =>
        _httpContextAccessor.HttpContext?.User?.FindFirst(ClaimTypes.Role)?.Value;

    public bool IsAuthenticated =>
        _httpContextAccessor.HttpContext?.User?.Identity?.IsAuthenticated ?? false;

    private Guid? GetGuidClaim(string claimType)
    {
        var value = _httpContextAccessor.HttpContext?.User?.FindFirst(claimType)?.Value;

        return Guid.TryParse(value, out var guid)
            ? guid
            : null;
    }
}