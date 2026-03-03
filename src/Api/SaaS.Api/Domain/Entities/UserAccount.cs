namespace SaaS.Api.Domain.Entities;

public class UserAccount
{
    public Guid Id { get; set; }
    public Guid StaffId { get; set; }

    public string Username { get; set; } = default!;
    public string PasswordHash { get; set; } = default!;
    public string Role { get; set; } = default!; // Owner, Admin, Staff

    public Staff Staff { get; set; } = default!;
}