namespace SaaS.Api.Domain.Entities;

public class Company
{
    public Guid Id { get; set; }
    public string Name { get; set; } = default!;
    public string Address { get; set; } = default!;
    public string ContactNumber { get; set; } = default!;
    public DateTime CreatedAt { get; set; }

    public ICollection<BusinessUnit> BusinessUnits { get; set; } = new List<BusinessUnit>();
    public ICollection<Staff> StaffMembers { get; set; } = new List<Staff>();
}