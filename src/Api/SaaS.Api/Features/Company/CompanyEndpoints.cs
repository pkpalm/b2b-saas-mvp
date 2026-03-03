using BCrypt.Net;
using Entities = SaaS.Api.Domain.Entities;
using SaaS.Api.Infrastructure.Persistence;

namespace SaaS.Api.Features.Company;

public static class CompanyEndpoints
{
    public static void MapCompanyEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/company");

        group.MapPost("/onboard", OnboardCompany)
             .AllowAnonymous();
    }

    private static async Task<IResult> OnboardCompany(
        OnboardCompanyRequest request,
        AppDbContext dbContext)
    {
        using var transaction = await dbContext.Database.BeginTransactionAsync();

        try
        {
            var company = new Entities.Company
            {
                Id = Guid.NewGuid(),
                Name = request.CompanyName,
                Address = request.Address,
                ContactNumber = request.ContactNumber,
                CreatedAt = DateTime.UtcNow
            };

            var defaultBusinessUnit = new Entities.BusinessUnit
            {
                Id = Guid.NewGuid(),
                Name = "Default BU",
                CompanyId = company.Id,
                CreatedAt = DateTime.UtcNow
            };

            var ownerStaff = new Entities.Staff
            {
                Id = Guid.NewGuid(),
                CompanyId = company.Id,
                FirstName = request.OwnerFirstName,
                LastName = request.OwnerLastName,
                CreatedAt = DateTime.UtcNow
            };

            var defaultPassword = "ChangeMe123!";

            var userAccount = new Entities.UserAccount
            {
                Id = Guid.NewGuid(),
                StaffId = ownerStaff.Id,
                Username = request.OwnerUsername,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(defaultPassword),
                Role = "Owner"
            };

            dbContext.Companies.Add(company);
            dbContext.BusinessUnits.Add(defaultBusinessUnit);
            dbContext.Staff.Add(ownerStaff);
            dbContext.UserAccounts.Add(userAccount);

            await dbContext.SaveChangesAsync();
            await transaction.CommitAsync();

            return Results.Ok(new
            {
                message = "Company onboarded successfully",
                defaultPassword
            });
        }
        catch
        {
            await transaction.RollbackAsync();
            return Results.BadRequest("Onboarding failed.");
        }
    }
}