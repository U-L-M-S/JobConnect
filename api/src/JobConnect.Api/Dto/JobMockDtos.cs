namespace JobConnect.Api.Dto;

public record JobMockOfferRequest(int EmployeeId, string BikeModel, int DurationMonths);

public record JobMockOfferResponse(string OfferId, decimal MonthlyRate, string Status, int EmployeeId);

public record JobMockApproveRequest(string OfferId);

public record JobMockLeaseResponse(string LeaseId, int EmployeeId, string Status, decimal MonthlyRate, string? OfferId = null);

public record JobMockCancelRequest
{
    public string Status { get; init; } = "cancelled";
}
