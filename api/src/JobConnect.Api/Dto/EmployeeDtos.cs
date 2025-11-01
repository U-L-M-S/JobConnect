namespace JobConnect.Api.Dto;

public record EmployeeDto(
    int Id,
    string ExternalId,
    string FirstName,
    string LastName,
    string Department,
    string Email,
    bool HasLease,
    string? JobRadEmployeeId
);

public record UpsertEmployeeRequest(
    string ExternalId,
    string FirstName,
    string LastName,
    string Department,
    string Email,
    bool HasLease,
    string? JobRadEmployeeId
);
