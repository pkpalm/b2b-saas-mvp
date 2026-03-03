using Microsoft.EntityFrameworkCore;
using Entities = SaaS.Api.Domain.Entities;
using SaaS.Api.Infrastructure.Persistence;
using SaaS.Api.Infrastructure.Security;

namespace SaaS.Api.Features.Staff;

public static class StaffEndpoints
{
    public static void MapStaffEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/staff")
                       .RequireAuthorization("OwnerOnly");

        group.MapPost("/", CreateStaff);
    }

    private static async Task<IResult> CreateStaff(
        CreateStaffRequest request,
        AppDbContext dbContext,
        ITenantProvider tenantProvider)
    {
        var companyId = tenantProvider.CompanyId!.Value;

        var businessUnit = await dbContext.BusinessUnits
            .FirstOrDefaultAsync(b => b.Id == request.BusinessUnitId);

        if (businessUnit == null)
            return Results.BadRequest("Invalid Business Unit.");

        var staff = new Entities.Staff
        {
            Id = Guid.NewGuid(),
            CompanyId = companyId,
            FirstName = request.FirstName,
            LastName = request.LastName,
            CreatedAt = DateTime.UtcNow
        };

        var staffBU = new Entities.StaffBusinessUnit
        {
            StaffId = staff.Id,
            BusinessUnitId = request.BusinessUnitId,
            Email = request.Email,
            ChatEnabled = false
        };

        dbContext.Staff.Add(staff);
        dbContext.StaffBusinessUnits.Add(staffBU);

        if (request.CreateLoginAccount)
        {
            if (string.IsNullOrWhiteSpace(request.Username) ||
                string.IsNullOrWhiteSpace(request.Role))
                return Results.BadRequest("Username and Role required.");

            var userAccount = new Entities.UserAccount
            {
                Id = Guid.NewGuid(),
                StaffId = staff.Id,
                Username = request.Username,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("ChangeMe123!"),
                Role = request.Role
            };

            dbContext.UserAccounts.Add(userAccount);
        }

        await dbContext.SaveChangesAsync();

        return Results.Ok(new
        {
            message = "Staff created",
            defaultPassword = request.CreateLoginAccount ? "ChangeMe123!" : null
        });
    }
}