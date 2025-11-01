using JobConnect.Api.Persistence;
using JobConnect.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JobConnect.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class SyncController : ControllerBase
{
    private readonly SyncCoordinator _coordinator;
    private readonly DataRepository _repository;

    public SyncController(SyncCoordinator coordinator, DataRepository repository)
    {
        _coordinator = coordinator;
        _repository = repository;
    }

    [HttpPost("run")]
    public async Task<ActionResult> Run(CancellationToken cancellationToken)
    {
        await _coordinator.RunSyncAsync(cancellationToken);
        var leases = _repository.GetLeases().Count;
        return Ok(new { status = "ok", leases });
    }
}
