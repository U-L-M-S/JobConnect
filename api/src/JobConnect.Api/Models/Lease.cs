namespace JobConnect.Api.Models;

public class Lease
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    public string? OfferId { get; set; }
    public string? LeaseIdentifier { get; set; }
    public string Status { get; set; } = "Pending";
    public decimal MonthlyRate { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
