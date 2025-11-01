using JobConnect.Api.Persistence;

namespace JobConnect.Api.Services;

public class SyncCoordinator
{
    private readonly JobMockClient _jobMockClient;
    private readonly DataRepository _repository;
    private readonly ILogger<SyncCoordinator> _logger;

    public SyncCoordinator(JobMockClient jobMockClient, DataRepository repository, ILogger<SyncCoordinator> logger)
    {
        _jobMockClient = jobMockClient;
        _repository = repository;
        _logger = logger;
    }

    public async Task RunSyncAsync(CancellationToken cancellationToken)
    {
        try
        {
            var leases = await _jobMockClient.FetchLeasesAsync(cancellationToken);
            foreach (var lease in leases)
            {
                _repository.UpsertLease(lease);
            }
            _logger.LogInformation("Sync completed with {Count} leases", leases.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Sync failed");
        }
    }
}
