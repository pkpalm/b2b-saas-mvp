using SaaS.Api.Infrastructure.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using SaaS.Api.Features.Company;
using SaaS.Api.Features.Auth;
using SaaS.Api.Common.Constants;
using SaaS.Api.Features.Staff;
using SaaS.Api.Infrastructure.External;
using SaaS.Api.Features.BusinessUnit;
using SaaS.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Default")));
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ITenantProvider, TenantProvider>();
builder.Services.AddScoped<JwtTokenService>();
builder.Services.AddHttpClient<ChatServiceClient>(client =>
{
    client.BaseAddress = new Uri("http://chatservice:8080");
});

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyHeader()
              .AllowAnyMethod()
              .AllowAnyOrigin();
    });
});
var jwtSettings = builder.Configuration.GetSection("Jwt");
var key = Encoding.UTF8.GetBytes(jwtSettings["Key"]!);

builder.Services
    .AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,

            ValidIssuer = jwtSettings["Issuer"],
            ValidAudience = jwtSettings["Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(key)
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("OwnerOnly",
        policy => policy.RequireRole(Roles.Owner));

    options.AddPolicy("AdminOrOwner",
        policy => policy.RequireRole(Roles.Owner, Roles.Admin));
});

var app = builder.Build();

app.MapGet("/health", () => Results.Ok("Healthy!"));

app.MapCompanyEndpoints();
app.MapAuthEndpoints();
app.MapStaffEndpoints();
app.MapBusinessUnitEndpoints();

app.UseCors();

app.UseAuthentication();
app.UseAuthorization();

app.Run();
