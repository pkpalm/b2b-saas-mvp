using Microsoft.EntityFrameworkCore;
using SaaS.Api.Infrastructure.External;
using SaaS.Api.Infrastructure.Persistence;
using SaaS.Api.Infrastructure.Security;
using Entities = SaaS.Api.Domain.Entities;

namespace SaaS.Api.Features.BusinessUnit;

public static class BusinessUnitEndpoints
{
    public static void MapBusinessUnitEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/business-units")
                       .RequireAuthorization("OwnerOnly");

        group.MapPost("/", CreateBusinessUnit);
    }

    private static async Task<IResult> CreateBusinessUnit(
        CreateBusinessUnitRequest request,
        AppDbContext dbContext,
        ITenantProvider tenantProvider,
        ChatServiceClient chatClient)
    {
        var companyId = tenantProvider.CompanyId!.Value;
        var ownerId = tenantProvider.UserId!.Value;

        using var transaction = await dbContext.Database.BeginTransactionAsync();

        try
        {
            var businessUnit = new Entities.BusinessUnit
            {
                Id = Guid.NewGuid(),
                Name = request.Name,
                CompanyId = companyId,
                CreatedAt = DateTime.UtcNow
            };

            dbContext.BusinessUnits.Add(businessUnit);
            await dbContext.SaveChangesAsync();

            var chatCreated = await chatClient.CreateWorkspaceAsync(
                businessUnit.Id,
                ownerId
            );

            if (!chatCreated)
                throw new Exception("Chat provisioning failed");

            await transaction.CommitAsync();

            return Results.Ok(new
            {
                message = "Business Unit created and chat provisioned"
            });
        }
        catch
        {
            await transaction.RollbackAsync();
            return Results.BadRequest("Failed to create Business Unit.");
        }
    }
}