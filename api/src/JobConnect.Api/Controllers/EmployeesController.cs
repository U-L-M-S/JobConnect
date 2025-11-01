using JobConnect.Api.Dto;
using JobConnect.Api.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JobConnect.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class EmployeesController : ControllerBase
{
    private readonly DataRepository _repository;

    public EmployeesController(DataRepository repository)
    {
        _repository = repository;
    }

    [HttpGet]
    public ActionResult<IEnumerable<EmployeeDto>> GetEmployees()
    {
        var employees = _repository.GetEmployees().Select(ToDto);
        return Ok(employees);
    }

    [HttpPost]
    public ActionResult<EmployeeDto> CreateEmployee([FromBody] UpsertEmployeeRequest request)
    {
        var created = _repository.AddEmployee(request);
        return Ok(ToDto(created));
    }

    [HttpPut("{id:int}")]
    public ActionResult<EmployeeDto> UpdateEmployee(int id, [FromBody] UpsertEmployeeRequest request)
    {
        var updated = _repository.UpdateEmployee(id, request);
        if (updated is null)
        {
            return NotFound();
        }

        return Ok(ToDto(updated));
    }

    [HttpDelete("{id:int}")]
    public IActionResult DeleteEmployee(int id)
    {
        var removed = _repository.DeleteEmployee(id);
        if (!removed)
        {
            return NotFound();
        }

        return NoContent();
    }

    private static EmployeeDto ToDto(Models.Employee employee) => new(
        employee.Id,
        employee.ExternalId,
        employee.FirstName,
        employee.LastName,
        employee.Department,
        employee.Email,
        employee.HasLease,
        employee.JobRadEmployeeId
    );
}
