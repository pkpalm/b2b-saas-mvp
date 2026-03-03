namespace SaaS.Api.Domain.Entities;

public class StaffBusinessUnit
{
    public Guid StaffId { get; set; }
    public Guid BusinessUnitId { get; set; }

    public string Email { get; set; } = default!;
    public bool ChatEnabled { get; set; }

    public Staff Staff { get; set; } = default!;
    public BusinessUnit BusinessUnit { get; set; } = default!;
}