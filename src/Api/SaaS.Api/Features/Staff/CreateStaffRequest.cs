namespace SaaS.Api.Features.Staff;

public class CreateStaffRequest
{
    public string FirstName { get; set; } = default!;
    public string LastName { get; set; } = default!;
    public Guid BusinessUnitId { get; set; }
    public string Email { get; set; } = default!;
    public bool CreateLoginAccount { get; set; }
    public string? Username { get; set; }
    public string? Role { get; set; }
}