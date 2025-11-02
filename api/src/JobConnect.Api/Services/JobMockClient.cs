using System.Net.Http.Json;
using JobConnect.Api.Dto;

namespace JobConnect.Api.Services;

public class JobMockClient
{
    private readonly IHttpClientFactory _clientFactory;
    private readonly IConfiguration _configuration;
    private readonly ILogger<JobMockClient> _logger;

    public JobMockClient(IHttpClientFactory clientFactory, IConfiguration configuration, ILogger<JobMockClient> logger)
    {
        _clientFactory = clientFactory;
        _configuration = configuration;
        _logger = logger;
    }

    private HttpClient CreateClient()
    {
        var client = _clientFactory.CreateClient(nameof(JobMockClient));
        var port = _configuration["JOBMOCK_PORT"] ?? "8082";
        var baseUrl = _configuration["JOBMOCK_BASE_URL"] ?? $"http://jobmock:{port}";
        client.BaseAddress = new Uri(baseUrl);
        var apiKey = _configuration["JOBMOCK_API_KEY"] ?? "mock_key_123";
        client.DefaultRequestHeaders.Remove("x-api-key");
        client.DefaultRequestHeaders.Add("x-api-key", apiKey);
        return client;
    }

    public async Task<JobMockOfferResponse?> CreateOfferAsync(JobMockOfferRequest request, CancellationToken cancellationToken)
    {
        using var client = CreateClient();
        var response = await client.PostAsJsonAsync("/api/v1/offers", request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            _logger.LogWarning("JobMock offer creation failed with {Status}", response.StatusCode);
            return null;
        }

        return await response.Content.ReadFromJsonAsync<JobMockOfferResponse>(cancellationToken: cancellationToken);
    }

    public async Task<JobMockLeaseResponse?> ApproveLeaseAsync(JobMockApproveRequest request, CancellationToken cancellationToken)
    {
        using var client = CreateClient();
        var response = await client.PostAsJsonAsync("/api/v1/leases", request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            _logger.LogWarning("JobMock lease approval failed with {Status}", response.StatusCode);
            return null;
        }

        return await response.Content.ReadFromJsonAsync<JobMockLeaseResponse>(cancellationToken: cancellationToken);
    }

    public async Task<JobMockLeaseResponse?> CancelLeaseAsync(string leaseId, CancellationToken cancellationToken)
    {
        using var client = CreateClient();
        var payload = new JobMockCancelRequest { Status = "cancelled" };
        var response = await client.PutAsJsonAsync($"/api/v1/leases/{leaseId}", payload, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            _logger.LogWarning("JobMock lease cancel failed with {Status}", response.StatusCode);
            return null;
        }

        return await response.Content.ReadFromJsonAsync<JobMockLeaseResponse>(cancellationToken: cancellationToken);
    }

    public async Task<IReadOnlyList<JobMockLeaseResponse>> FetchLeasesAsync(CancellationToken cancellationToken)
    {
        using var client = CreateClient();
        var response = await client.GetAsync("/api/v1/leases", cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            _logger.LogWarning("JobMock lease fetch failed with {Status}", response.StatusCode);
            return Array.Empty<JobMockLeaseResponse>();
        }

        var leases = await response.Content.ReadFromJsonAsync<List<JobMockLeaseResponse>>(cancellationToken: cancellationToken);
        if (leases is null)
        {
            return Array.Empty<JobMockLeaseResponse>();
        }

        return leases;
    }
}
