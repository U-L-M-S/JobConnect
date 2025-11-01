namespace JobConnect.Api.Models;

public class Employee
{
    public int Id { get; set; }
    public string ExternalId { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public bool HasLease { get; set; }
    public string? JobRadEmployeeId { get; set; }
}
