using EmployeeManagementApi.Data;
using EmployeeManagementApi.DTOs;
using EmployeeManagementApi.Models;
using EmployeeManagementApi.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagementApi.Controllers;

[ApiController]
[Route("api/employees")]
public sealed class EmployeesController(EmployeeDbContext db, IEmployeeService employeeService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<List<EmployeeResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<EmployeeResponse>>> GetAll(CancellationToken cancellationToken)
    {
        var employees = await db.Employees
            .AsNoTracking()
            .Include(employee => employee.Department)
            .Select(employee => new EmployeeResponse
            {
                Id = employee.Id,
                FirstName = employee.FirstName,
                LastName = employee.LastName,
                Email = employee.Email,
                HireDate = employee.HireDate,
                DepartmentId = employee.DepartmentId,
                DepartmentName = employee.Department.Name
            })
            .ToListAsync(cancellationToken);

        return Ok(employees);
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType<EmployeeResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EmployeeResponse>> GetById(int id, CancellationToken cancellationToken)
    {
        var employee = await db.Employees
            .AsNoTracking()
            .Include(item => item.Department)
            .Where(item => item.Id == id)
            .Select(item => new EmployeeResponse
            {
                Id = item.Id,
                FirstName = item.FirstName,
                LastName = item.LastName,
                Email = item.Email,
                HireDate = item.HireDate,
                DepartmentId = item.DepartmentId,
                DepartmentName = item.Department.Name
            })
            .SingleOrDefaultAsync(cancellationToken);

        return employee is null ? NotFound() : Ok(employee);
    }

    [HttpPost]
    [ProducesResponseType<EmployeeResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<EmployeeResponse>> Create(EmployeeCreateRequest request, CancellationToken cancellationToken)
    {
        var result = await employeeService.CreateAsync(request, cancellationToken);
        return result.Status switch
        {
            EmployeeServiceStatus.Success when result.Employee is not null =>
                CreatedAtAction(nameof(GetById), new { id = result.Employee.Id }, result.Employee),
            EmployeeServiceStatus.Invalid => BadRequest(new { message = result.Message }),
            EmployeeServiceStatus.Conflict => Conflict(new { message = result.Message }),
            _ => throw new InvalidOperationException("Employee creation returned an invalid result.")
        };
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType<EmployeeResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<EmployeeResponse>> Update(int id, EmployeeUpdateRequest request, CancellationToken cancellationToken)
    {
        var result = await employeeService.UpdateAsync(id, request, cancellationToken);
        return result.Status switch
        {
            EmployeeServiceStatus.Success when result.Employee is not null => Ok(result.Employee),
            EmployeeServiceStatus.NotFound => NotFound(),
            EmployeeServiceStatus.Invalid => BadRequest(new { message = result.Message }),
            EmployeeServiceStatus.Conflict => Conflict(new { message = result.Message }),
            _ => throw new InvalidOperationException("Employee update returned an invalid result.")
        };
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var employee = await db.Employees.FindAsync([id], cancellationToken);
        if (employee is null)
            return NotFound();

        db.Employees.Remove(employee);
        await db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

}
