namespace SaaS.Api.Infrastructure.External;

using System.Net.Http.Json;

public class ChatServiceClient
{
    private readonly HttpClient _httpClient;

    public ChatServiceClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<bool> CreateWorkspaceAsync(Guid businessUnitId, Guid ownerStaffId)
    {
        var response = await _httpClient.PostAsJsonAsync(
            "/api/workspaces",
            new
            {
                BusinessUnitId = businessUnitId,
                OwnerStaffId = ownerStaffId
            });

        return response.IsSuccessStatusCode;
    }
}