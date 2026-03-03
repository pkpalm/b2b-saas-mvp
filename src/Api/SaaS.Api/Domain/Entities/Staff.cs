namespace SaaS.Api.Domain.Entities;

public class Staff
{
    public Guid Id { get; set; }
    public Guid CompanyId { get; set; }
    public string FirstName { get; set; } = default!;
    public string LastName { get; set; } = default!;
    public DateTime CreatedAt { get; set; }

    public Company Company { get; set; } = default!;
    public UserAccount? UserAccount { get; set; }

    public ICollection<StaffBusinessUnit> BusinessUnits { get; set; } = new List<StaffBusinessUnit>();
}