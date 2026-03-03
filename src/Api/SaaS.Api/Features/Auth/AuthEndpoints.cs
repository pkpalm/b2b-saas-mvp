using Microsoft.EntityFrameworkCore;
using BCrypt.Net;
using SaaS.Api.Infrastructure.Persistence;
using SaaS.Api.Infrastructure.Security;

namespace SaaS.Api.Features.Auth;

public static class AuthEndpoints
{
    public static void MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/auth");

        group.MapPost("/login", Login)
             .AllowAnonymous();
    }

    private static async Task<IResult> Login(
        LoginRequest request,
        AppDbContext dbContext,
        JwtTokenService tokenService)
    {
        var user = await dbContext.UserAccounts
            .Include(u => u.Staff)
            .FirstOrDefaultAsync(u => u.Username == request.Username);

        if (user == null)
            return Results.Unauthorized();

        var passwordValid = BCrypt.Net.BCrypt.Verify(
            request.Password,
            user.PasswordHash
        );

        if (!passwordValid)
            return Results.Unauthorized();

        var token = tokenService.GenerateToken(
            userId: user.StaffId,
            companyId: user.Staff.CompanyId,
            role: user.Role
        );

        return Results.Ok(new LoginResponse
        {
            Token = token
        });
    }
}
