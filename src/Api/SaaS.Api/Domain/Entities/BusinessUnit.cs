namespace SaaS.Api.Domain.Entities;

public class BusinessUnit
{
    public Guid Id { get; set; }
    public Guid CompanyId { get; set; }
    public string Name { get; set; } = default!;
    public DateTime CreatedAt { get; set; }

    public Company Company { get; set; } = default!;
    public ICollection<StaffBusinessUnit> StaffLinks { get; set; } = new List<StaffBusinessUnit>();
}