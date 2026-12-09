using System.ComponentModel.DataAnnotations;
using EmployeeManagementApi.Data;
using EmployeeManagementApi.DTOs;
using EmployeeManagementApi.Models;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagementApi.Services;

public interface IEmployeeService
{
    Task<EmployeeServiceResult> CreateAsync(
        EmployeeCreateRequest request,
        CancellationToken cancellationToken = default);

    Task<EmployeeServiceResult> UpdateAsync(
        int id,
        EmployeeUpdateRequest request,
        CancellationToken cancellationToken = default);
}

public sealed class EmployeeService(EmployeeDbContext db) : IEmployeeService
{
    public async Task<EmployeeServiceResult> CreateAsync(
        EmployeeCreateRequest request,
        CancellationToken cancellationToken = default)
    {
        var validationMessage = ValidateRequest(request);
        if (validationMessage is not null)
            return EmployeeServiceResult.Invalid(validationMessage);

        var department = await db.Departments
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == request.DepartmentId, cancellationToken);
        if (department is null)
            return EmployeeServiceResult.Invalid("DepartmentId does not reference an existing department.");

        var email = request.Email.Trim();
        if (await EmailExistsAsync(email, null, cancellationToken))
            return EmployeeServiceResult.Conflict("An employee with this email already exists.");

        var employee = new Employee
        {
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            Email = email,
            HireDate = request.HireDate,
            DepartmentId = request.DepartmentId
        };
        db.Employees.Add(employee);
        var saveConflict = await SaveChangesAsync(email, null, cancellationToken);
        if (saveConflict is not null)
            return saveConflict;

        return EmployeeServiceResult.Success(ToResponse(employee, department.Name));
    }

    public async Task<EmployeeServiceResult> UpdateAsync(
        int id,
        EmployeeUpdateRequest request,
        CancellationToken cancellationToken = default)
    {
        var employee = await db.Employees
            .SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (employee is null)
            return EmployeeServiceResult.Missing("Employee was not found.");

        var validationMessage = ValidateRequest(request);
        if (validationMessage is not null)
            return EmployeeServiceResult.Invalid(validationMessage);

        var department = await db.Departments
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == request.DepartmentId, cancellationToken);
        if (department is null)
            return EmployeeServiceResult.Invalid("DepartmentId does not reference an existing department.");

        var email = request.Email.Trim();
        if (await EmailExistsAsync(email, id, cancellationToken))
            return EmployeeServiceResult.Conflict("An employee with this email already exists.");

        employee.FirstName = request.FirstName.Trim();
        employee.LastName = request.LastName.Trim();
        employee.Email = email;
        employee.HireDate = request.HireDate;
        employee.DepartmentId = request.DepartmentId;
        var saveConflict = await SaveChangesAsync(email, id, cancellationToken);
        if (saveConflict is not null)
            return saveConflict;

        return EmployeeServiceResult.Success(ToResponse(employee, department.Name));
    }

    private async Task<EmployeeServiceResult?> SaveChangesAsync(
        string email,
        int? excludedEmployeeId,
        CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return null;
        }
        catch (DbUpdateException)
        {
            if (await EmailExistsAsync(email, excludedEmployeeId, cancellationToken))
                return EmployeeServiceResult.Conflict("An employee with this email already exists.");

            throw;
        }
    }

    private async Task<bool> EmailExistsAsync(
        string email,
        int? excludedEmployeeId,
        CancellationToken cancellationToken) =>
        await db.Employees.AnyAsync(
            item => item.Id != excludedEmployeeId && item.Email.ToLower() == email.ToLower(),
            cancellationToken);

    private static string? ValidateRequest(EmployeeCreateRequest request) =>
        ValidateRequest((object)request, request.FirstName, request.LastName, request.Email, request.HireDate, request.DepartmentId);

    private static string? ValidateRequest(EmployeeUpdateRequest request) =>
        ValidateRequest((object)request, request.FirstName, request.LastName, request.Email, request.HireDate, request.DepartmentId);

    private static string? ValidateRequest(
        object request,
        string firstName,
        string lastName,
        string email,
        DateOnly hireDate,
        int departmentId)
    {
        var validationResults = new List<ValidationResult>();
        if (!Validator.TryValidateObject(request, new ValidationContext(request), validationResults, validateAllProperties: true))
            return validationResults[0].ErrorMessage ?? "Employee request is invalid.";

        if (string.IsNullOrWhiteSpace(firstName) || string.IsNullOrWhiteSpace(lastName) || string.IsNullOrWhiteSpace(email))
            return "Employee names and email must not be blank.";

        if (hireDate == default || hireDate > DateOnly.FromDateTime(DateTime.UtcNow))
            return "HireDate must be a valid date that is not in the future.";

        if (departmentId < 1)
            return "DepartmentId must be greater than zero.";

        return null;
    }

    private static EmployeeResponse ToResponse(Employee employee, string departmentName) =>
        new()
        {
            Id = employee.Id,
            FirstName = employee.FirstName,
            LastName = employee.LastName,
            Email = employee.Email,
            HireDate = employee.HireDate,
            DepartmentId = employee.DepartmentId,
            DepartmentName = departmentName
        };
}

public enum EmployeeServiceStatus
{
    Success,
    Invalid,
    Conflict,
    NotFound
}

public sealed record EmployeeServiceResult(
    EmployeeServiceStatus Status,
    EmployeeResponse? Employee,
    string? Message)
{
    public static EmployeeServiceResult Success(EmployeeResponse employee) =>
        new(EmployeeServiceStatus.Success, employee, null);

    public static EmployeeServiceResult Invalid(string message) =>
        new(EmployeeServiceStatus.Invalid, null, message);

    public static EmployeeServiceResult Conflict(string message) =>
        new(EmployeeServiceStatus.Conflict, null, message);

    public static EmployeeServiceResult Missing(string message) =>
        new(EmployeeServiceStatus.NotFound, null, message);
}
