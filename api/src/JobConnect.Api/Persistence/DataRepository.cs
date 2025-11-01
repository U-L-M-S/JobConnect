using System.Text.Json;
using JobConnect.Api.Dto;
using JobConnect.Api.Models;
using JobConnect.Api.Services;

namespace JobConnect.Api.Persistence;

public class DataRepository
{
    private readonly object _lock = new();
    private readonly List<User> _users = new();
    private readonly List<Employee> _employees = new();
    private readonly List<Lease> _leases = new();
    private readonly List<EventLogEntry> _events = new();
    private readonly PasswordHasher _passwordHasher;
    private readonly ILogger<DataRepository> _logger;

    private int _userSequence = 0;
    private int _employeeSequence = 0;
    private int _leaseSequence = 0;
    private int _eventSequence = 0;

    public DataRepository(PasswordHasher passwordHasher, ILogger<DataRepository> logger)
    {
        _passwordHasher = passwordHasher;
        _logger = logger;
        Seed();
    }

    private void Seed()
    {
        lock (_lock)
        {
            if (_users.Count > 0)
            {
                return;
            }

            var (hash, salt) = _passwordHasher.HashPassword("demo123!");
            _users.Add(new User
            {
                Id = ++_userSequence,
                Username = "demo",
                PasswordHash = hash,
                PasswordSalt = salt,
                CreatedAt = DateTime.UtcNow
            });

            var employees = new List<Employee>
            {
                new()
                {
                    Id = ++_employeeSequence,
                    ExternalId = "E100",
                    FirstName = "Maria",
                    LastName = "Klein",
                    Department = "Marketing",
                    Email = "maria.klein@example.com",
                    HasLease = true,
                    JobRadEmployeeId = "JR-100"
                },
                new()
                {
                    Id = ++_employeeSequence,
                    ExternalId = "E101",
                    FirstName = "Jonas",
                    LastName = "Weber",
                    Department = "IT",
                    Email = "jonas.weber@example.com",
                    HasLease = false,
                    JobRadEmployeeId = null
                },
                new()
                {
                    Id = ++_employeeSequence,
                    ExternalId = "E102",
                    FirstName = "Lara",
                    LastName = "Schmidt",
                    Department = "HR",
                    Email = "lara.schmidt@example.com",
                    HasLease = false,
                    JobRadEmployeeId = null
                }
            };

            _employees.AddRange(employees);

            _leases.Add(new Lease
            {
                Id = ++_leaseSequence,
                EmployeeId = employees[0].Id,
                OfferId = "O500",
                LeaseIdentifier = "L500",
                Status = "Active",
                MonthlyRate = 89.99m,
                CreatedAt = DateTime.UtcNow.AddMonths(-6),
                UpdatedAt = DateTime.UtcNow
            });

            LogEvent("api", "seed", new { seeded = true });
        }
    }

    public User? FindUser(string username)
    {
        lock (_lock)
        {
            return _users.FirstOrDefault(u => u.Username.Equals(username, StringComparison.OrdinalIgnoreCase));
        }
    }

    public IReadOnlyList<Employee> GetEmployees()
    {
        lock (_lock)
        {
            return _employees.Select(CloneEmployee).ToList();
        }
    }

    public Employee? GetEmployee(int id)
    {
        lock (_lock)
        {
            var employee = _employees.FirstOrDefault(e => e.Id == id);
            return employee is null ? null : CloneEmployee(employee);
        }
    }

    public Employee AddEmployee(UpsertEmployeeRequest request)
    {
        lock (_lock)
        {
            var employee = new Employee
            {
                Id = ++_employeeSequence,
                ExternalId = request.ExternalId,
                FirstName = request.FirstName,
                LastName = request.LastName,
                Department = request.Department,
                Email = request.Email,
                HasLease = request.HasLease,
                JobRadEmployeeId = request.JobRadEmployeeId
            };

            _employees.Add(employee);
            LogEvent("api", "employee.created", employee);
            return CloneEmployee(employee);
        }
    }

    public Employee? UpdateEmployee(int id, UpsertEmployeeRequest request)
    {
        lock (_lock)
        {
            var employee = _employees.FirstOrDefault(e => e.Id == id);
            if (employee is null)
            {
                return null;
            }

            employee.ExternalId = request.ExternalId;
            employee.FirstName = request.FirstName;
            employee.LastName = request.LastName;
            employee.Department = request.Department;
            employee.Email = request.Email;
            employee.HasLease = request.HasLease;
            employee.JobRadEmployeeId = request.JobRadEmployeeId;
            LogEvent("api", "employee.updated", employee);
            return CloneEmployee(employee);
        }
    }

    public bool DeleteEmployee(int id)
    {
        lock (_lock)
        {
            var employee = _employees.FirstOrDefault(e => e.Id == id);
            if (employee is null)
            {
                return false;
            }

            _employees.Remove(employee);
            _leases.RemoveAll(l => l.EmployeeId == id);
            LogEvent("api", "employee.deleted", new { id });
            return true;
        }
    }

    public IReadOnlyList<Lease> GetLeases()
    {
        lock (_lock)
        {
            return _leases.Select(CloneLease).ToList();
        }
    }

    public Lease CreateOrUpdateLeaseForOffer(int employeeId, string offerId, decimal rate, string status)
    {
        lock (_lock)
        {
            var lease = _leases.FirstOrDefault(l => l.OfferId == offerId) ?? new Lease
            {
                Id = ++_leaseSequence,
                EmployeeId = employeeId,
                OfferId = offerId,
                CreatedAt = DateTime.UtcNow
            };

            lease.MonthlyRate = rate;
            lease.Status = status;
            lease.UpdatedAt = DateTime.UtcNow;

            if (!_leases.Contains(lease))
            {
                _leases.Add(lease);
            }

            UpdateEmployeeLeaseFlag(employeeId, status);
            LogEvent("api", "lease.offer", lease);
            return CloneLease(lease);
        }
    }

    public Lease? ApproveLease(string offerId, string leaseId, decimal monthlyRate)
    {
        lock (_lock)
        {
            var lease = _leases.FirstOrDefault(l => l.OfferId == offerId);
            if (lease is null)
            {
                return null;
            }

            lease.LeaseIdentifier = leaseId;
            lease.MonthlyRate = monthlyRate;
            lease.Status = "Approved";
            lease.UpdatedAt = DateTime.UtcNow;
            UpdateEmployeeLeaseFlag(lease.EmployeeId, "Approved");
            LogEvent("api", "lease.approved", lease);
            return CloneLease(lease);
        }
    }

    public Lease? CancelLease(string leaseId)
    {
        lock (_lock)
        {
            var lease = _leases.FirstOrDefault(l => l.LeaseIdentifier == leaseId);
            if (lease is null)
            {
                return null;
            }

            lease.Status = "Cancelled";
            lease.UpdatedAt = DateTime.UtcNow;
            UpdateEmployeeLeaseFlag(lease.EmployeeId, "Cancelled");
            LogEvent("api", "lease.cancelled", lease);
            return CloneLease(lease);
        }
    }

    public void UpsertLease(JobMockLeaseResponse leaseResponse)
    {
        lock (_lock)
        {
            var lease = _leases.FirstOrDefault(l => l.LeaseIdentifier == leaseResponse.LeaseId || l.OfferId == leaseResponse.OfferId);
            if (lease is null)
            {
                lease = new Lease
                {
                    Id = ++_leaseSequence,
                    EmployeeId = leaseResponse.EmployeeId,
                    OfferId = leaseResponse.OfferId,
                    CreatedAt = DateTime.UtcNow
                };
                _leases.Add(lease);
            }

            lease.LeaseIdentifier = leaseResponse.LeaseId;
            lease.Status = leaseResponse.Status;
            lease.MonthlyRate = leaseResponse.MonthlyRate;
            lease.UpdatedAt = DateTime.UtcNow;
            UpdateEmployeeLeaseFlag(lease.EmployeeId, lease.Status);
            LogEvent("sync", "lease.synced", lease);
        }
    }

    public void LogEvent(string source, string type, object payload)
    {
        lock (_lock)
        {
            _events.Add(new EventLogEntry
            {
                Id = ++_eventSequence,
                Source = source,
                Type = type,
                PayloadJson = JsonSerializer.Serialize(payload),
                CreatedAt = DateTime.UtcNow
            });
        }
    }

    private static Employee CloneEmployee(Employee employee) => new()
    {
        Id = employee.Id,
        ExternalId = employee.ExternalId,
        FirstName = employee.FirstName,
        LastName = employee.LastName,
        Department = employee.Department,
        Email = employee.Email,
        HasLease = employee.HasLease,
        JobRadEmployeeId = employee.JobRadEmployeeId
    };

    private static Lease CloneLease(Lease lease) => new()
    {
        Id = lease.Id,
        EmployeeId = lease.EmployeeId,
        OfferId = lease.OfferId,
        LeaseIdentifier = lease.LeaseIdentifier,
        Status = lease.Status,
        MonthlyRate = lease.MonthlyRate,
        CreatedAt = lease.CreatedAt,
        UpdatedAt = lease.UpdatedAt
    };

    private void UpdateEmployeeLeaseFlag(int employeeId, string status)
    {
        var employee = _employees.FirstOrDefault(e => e.Id == employeeId);
        if (employee is null)
        {
            return;
        }

        employee.HasLease = status.Equals("Approved", StringComparison.OrdinalIgnoreCase) ||
                             status.Equals("Active", StringComparison.OrdinalIgnoreCase);
    }
}
