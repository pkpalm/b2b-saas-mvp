namespace SaaS.Api.Features.Company;

public class OnboardCompanyRequest
{
    public string CompanyName { get; set; } = default!;
    public string Address { get; set; } = default!;
    public string ContactNumber { get; set; } = default!;

    public string OwnerFirstName { get; set; } = default!;
    public string OwnerLastName { get; set; } = default!;
    public string OwnerUsername { get; set; } = default!;
}