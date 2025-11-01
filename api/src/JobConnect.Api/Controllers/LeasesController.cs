using JobConnect.Api.Dto;
using JobConnect.Api.Persistence;
using JobConnect.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JobConnect.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class LeasesController : ControllerBase
{
    private readonly DataRepository _repository;
    private readonly JobMockClient _jobMockClient;
    private readonly ILogger<LeasesController> _logger;

    public LeasesController(DataRepository repository, JobMockClient jobMockClient, ILogger<LeasesController> logger)
    {
        _repository = repository;
        _jobMockClient = jobMockClient;
        _logger = logger;
    }

    [HttpGet]
    public ActionResult<IEnumerable<LeaseDto>> GetLeases()
    {
        var leases = _repository.GetLeases().Select(ToDto);
        return Ok(leases);
    }

    [HttpPost("offers")]
    public async Task<ActionResult<OfferResponse>> CreateOffer([FromBody] CreateOfferRequest request, CancellationToken cancellationToken)
    {
        var employee = _repository.GetEmployee(request.EmployeeId);
        if (employee is null)
        {
            return NotFound($"Employee {request.EmployeeId} not found");
        }

        var jobRequest = new JobMockOfferRequest(request.EmployeeId, request.BikeModel, request.DurationMonths);
        var offer = await _jobMockClient.CreateOfferAsync(jobRequest, cancellationToken);
        if (offer is null)
        {
            return StatusCode(StatusCodes.Status502BadGateway, "Failed to create offer in JobMock API");
        }

        _repository.CreateOrUpdateLeaseForOffer(employee.Id, offer.OfferId, offer.MonthlyRate, offer.Status);
        return Ok(new OfferResponse(offer.OfferId, offer.MonthlyRate, offer.Status));
    }

    [HttpPost("approve")]
    public async Task<ActionResult<LeaseDto>> Approve([FromBody] ApproveLeaseRequest request, CancellationToken cancellationToken)
    {
        var jobRequest = new JobMockApproveRequest(request.OfferId);
        var leaseResponse = await _jobMockClient.ApproveLeaseAsync(jobRequest, cancellationToken);
        if (leaseResponse is null)
        {
            return StatusCode(StatusCodes.Status502BadGateway, "Failed to approve lease in JobMock API");
        }

        var updated = _repository.ApproveLease(request.OfferId, leaseResponse.LeaseId, leaseResponse.MonthlyRate);
        if (updated is null)
        {
            _logger.LogWarning("Lease with offer {OfferId} missing when approving", request.OfferId);
            return NotFound($"Offer {request.OfferId} not found");
        }

        return Ok(ToDto(updated));
    }

    [HttpPost("cancel")]
    public async Task<ActionResult<LeaseDto>> Cancel([FromBody] CancelLeaseRequest request, CancellationToken cancellationToken)
    {
        var leaseResponse = await _jobMockClient.CancelLeaseAsync(request.LeaseId, cancellationToken);
        if (leaseResponse is null)
        {
            return StatusCode(StatusCodes.Status502BadGateway, "Failed to cancel lease in JobMock API");
        }

        var updated = _repository.CancelLease(request.LeaseId);
        if (updated is null)
        {
            return NotFound($"Lease {request.LeaseId} not found");
        }

        return Ok(ToDto(updated));
    }

    private static LeaseDto ToDto(Models.Lease lease) => new(
        lease.Id,
        lease.EmployeeId,
        lease.OfferId,
        lease.LeaseIdentifier,
        lease.Status,
        lease.MonthlyRate,
        lease.CreatedAt,
        lease.UpdatedAt
    );
}
