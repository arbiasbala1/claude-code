using EmployeeManagementApi.Data;
using EmployeeManagementApi.DTOs;
using EmployeeManagementApi.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagementApi.Controllers;

[ApiController]
[Route("api/departments")]
public sealed class DepartmentsController(EmployeeDbContext db) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<List<DepartmentResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<DepartmentResponse>>> GetAll(CancellationToken cancellationToken)
    {
        var departments = await db.Departments
            .AsNoTracking()
            .Select(department => new DepartmentResponse
            {
                Id = department.Id,
                Name = department.Name,
                EmployeeCount = department.Employees.Count
            })
            .ToListAsync(cancellationToken);

        return Ok(departments);
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType<DepartmentResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DepartmentResponse>> GetById(int id, CancellationToken cancellationToken)
    {
        var department = await db.Departments
            .AsNoTracking()
            .Where(item => item.Id == id)
            .Select(item => new DepartmentResponse
            {
                Id = item.Id,
                Name = item.Name,
                EmployeeCount = item.Employees.Count
            })
            .SingleOrDefaultAsync(cancellationToken);

        return department is null ? NotFound() : Ok(department);
    }

    [HttpPost]
    [ProducesResponseType<DepartmentResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<DepartmentResponse>> Create(DepartmentCreateRequest request, CancellationToken cancellationToken)
    {
        var name = request.Name.Trim();
        if (name.Length == 0)
            return BadRequest(new { message = "Name must not be blank." });

        if (await db.Departments.AnyAsync(item => item.Name.ToLower() == name.ToLower(), cancellationToken))
            return Conflict(new { message = "A department with this name already exists." });

        var department = new Department { Name = name };
        db.Departments.Add(department);
        await db.SaveChangesAsync(cancellationToken);

        var response = new DepartmentResponse
        {
            Id = department.Id,
            Name = department.Name,
            EmployeeCount = 0
        };
        return CreatedAtAction(nameof(GetById), new { id = department.Id }, response);
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType<DepartmentResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<DepartmentResponse>> Update(int id, DepartmentUpdateRequest request, CancellationToken cancellationToken)
    {
        var department = await db.Departments
            .SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (department is null)
            return NotFound();

        var name = request.Name.Trim();
        if (name.Length == 0)
            return BadRequest(new { message = "Name must not be blank." });

        if (await db.Departments.AnyAsync(
                item => item.Id != id && item.Name.ToLower() == name.ToLower(),
                cancellationToken))
            return Conflict(new { message = "A department with this name already exists." });

        department.Name = name;
        await db.SaveChangesAsync(cancellationToken);

        return Ok(new DepartmentResponse
        {
            Id = department.Id,
            Name = department.Name,
            EmployeeCount = await db.Employees.CountAsync(item => item.DepartmentId == id, cancellationToken)
        });
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var department = await db.Departments.SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (department is null)
            return NotFound();
        if (await db.Employees.AnyAsync(item => item.DepartmentId == id, cancellationToken))
            return Conflict(new { message = "The department cannot be deleted because it has employees." });

        db.Departments.Remove(department);
        await db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }
}
