namespace SaaS.Api.Infrastructure.Security;

public interface ITenantProvider
{
    Guid? CompanyId { get; }
    Guid? UserId { get; }
    string? Role { get; }
    bool IsAuthenticated { get; }
}