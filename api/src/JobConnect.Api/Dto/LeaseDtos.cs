namespace JobConnect.Api.Dto;

public record LeaseDto(
    int Id,
    int EmployeeId,
    string? OfferId,
    string? LeaseId,
    string Status,
    decimal MonthlyRate,
    DateTime CreatedAt,
    DateTime UpdatedAt
);

public record CreateOfferRequest(int EmployeeId, string BikeModel, int DurationMonths);

public record OfferResponse(string OfferId, decimal MonthlyRate, string Status);

public record ApproveLeaseRequest(string OfferId);

public record CancelLeaseRequest(string LeaseId);
