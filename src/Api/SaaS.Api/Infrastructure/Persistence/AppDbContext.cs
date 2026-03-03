using Microsoft.EntityFrameworkCore;
using SaaS.Api.Domain.Entities;
using SaaS.Api.Infrastructure.Security;

namespace SaaS.Api.Infrastructure.Persistence;

public class AppDbContext(
    DbContextOptions<AppDbContext> options,
    ITenantProvider tenantProvider) : DbContext(options)
{
    private readonly ITenantProvider _tenantProvider = tenantProvider;

    public DbSet<Company> Companies => Set<Company>();
    public DbSet<BusinessUnit> BusinessUnits => Set<BusinessUnit>();
    public DbSet<Staff> Staff => Set<Staff>();
    public DbSet<StaffBusinessUnit> StaffBusinessUnits => Set<StaffBusinessUnit>();
    public DbSet<UserAccount> UserAccounts => Set<UserAccount>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        ConfigureCompany(modelBuilder);
        ConfigureBusinessUnit(modelBuilder);
        ConfigureStaff(modelBuilder);
        ConfigureStaffBusinessUnit(modelBuilder);
        ConfigureUserAccount(modelBuilder);

        ApplyTenantFilters(modelBuilder);
    }

    private void ConfigureCompany(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Company>(entity =>
        {
            entity.HasKey(x => x.Id);

            entity.Property(x => x.Name).IsRequired().HasMaxLength(200);
            entity.Property(x => x.Address).IsRequired().HasMaxLength(500);
            entity.Property(x => x.ContactNumber).IsRequired().HasMaxLength(50);

            entity.HasIndex(x => x.Name).IsUnique();
        });
    }

    private void ConfigureBusinessUnit(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<BusinessUnit>(entity =>
        {
            entity.HasKey(x => x.Id);

            entity.Property(x => x.Name).IsRequired().HasMaxLength(200);

            entity.HasOne(x => x.Company)
                .WithMany(x => x.BusinessUnits)
                .HasForeignKey(x => x.CompanyId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(x => new { x.CompanyId, x.Name }).IsUnique();
        });
    }

    private void ConfigureStaff(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Staff>(entity =>
        {
            entity.HasKey(x => x.Id);

            entity.Property(x => x.FirstName).IsRequired().HasMaxLength(100);
            entity.Property(x => x.LastName).IsRequired().HasMaxLength(100);

            entity.HasOne(x => x.Company)
                .WithMany(x => x.StaffMembers)
                .HasForeignKey(x => x.CompanyId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }

    private void ConfigureStaffBusinessUnit(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<StaffBusinessUnit>(entity =>
        {
            entity.HasKey(x => new { x.StaffId, x.BusinessUnitId });

            entity.Property(x => x.Email)
                .IsRequired()
                .HasMaxLength(200);

            entity.HasOne(x => x.Staff)
                .WithMany(x => x.BusinessUnits)
                .HasForeignKey(x => x.StaffId);

            entity.HasOne(x => x.BusinessUnit)
                .WithMany(x => x.StaffLinks)
                .HasForeignKey(x => x.BusinessUnitId);

            entity.HasIndex(x => new { x.BusinessUnitId, x.Email }).IsUnique();
        });
    }

    private void ConfigureUserAccount(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<UserAccount>(entity =>
        {
            entity.HasKey(x => x.Id);

            entity.Property(x => x.Username)
                .IsRequired()
                .HasMaxLength(100);

            entity.Property(x => x.PasswordHash)
                .IsRequired();

            entity.Property(x => x.Role)
                .IsRequired()
                .HasMaxLength(50);

            entity.HasOne(x => x.Staff)
                .WithOne(x => x.UserAccount)
                .HasForeignKey<UserAccount>(x => x.StaffId);

            entity.HasIndex(x => x.Username).IsUnique();
        });
    }

    private void ApplyTenantFilters(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<BusinessUnit>()
            .HasQueryFilter(b => !_tenantProvider.IsAuthenticated 
                                || b.CompanyId == _tenantProvider.CompanyId);

        modelBuilder.Entity<Staff>()
            .HasQueryFilter(s => !_tenantProvider.IsAuthenticated 
                                || s.CompanyId == _tenantProvider.CompanyId);

        modelBuilder.Entity<UserAccount>()
            .HasQueryFilter(u => !_tenantProvider.IsAuthenticated 
                                || u.Staff.CompanyId == _tenantProvider.CompanyId);
    }
}