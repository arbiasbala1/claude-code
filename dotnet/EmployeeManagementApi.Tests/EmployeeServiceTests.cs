using EmployeeManagementApi.Data;
using EmployeeManagementApi.DTOs;
using EmployeeManagementApi.Models;
using EmployeeManagementApi.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace EmployeeManagementApi.Tests;

public sealed class EmployeeServiceTests
{
    [Fact]
    public async Task CreateAsync_trims_fields_and_returns_the_created_employee()
    {
        await using var fixture = await DatabaseFixture.CreateAsync();
        var result = await fixture.Service.CreateAsync(CreateRequest());

        Assert.Equal(EmployeeServiceStatus.Success, result.Status);
        Assert.NotNull(result.Employee);
        Assert.True(result.Employee.Id > 0);
        Assert.Equal("Ada", result.Employee.FirstName);
        Assert.Equal("Lovelace", result.Employee.LastName);
        Assert.Equal("ada@example.com", result.Employee.Email);
        Assert.Equal("Engineering", result.Employee.DepartmentName);
    }

    [Theory]
    [InlineData("", "Lovelace", "ada@example.com")]
    [InlineData("Ada", "", "ada@example.com")]
    [InlineData("Ada", "Lovelace", "not-an-email")]
    public async Task CreateAsync_rejects_invalid_employee_fields(string firstName, string lastName, string email)
    {
        await using var fixture = await DatabaseFixture.CreateAsync();
        var request = CreateRequest();
        request.FirstName = firstName;
        request.LastName = lastName;
        request.Email = email;

        var result = await fixture.Service.CreateAsync(request);

        Assert.Equal(EmployeeServiceStatus.Invalid, result.Status);
        Assert.Null(result.Employee);
        Assert.NotNull(result.Message);
        Assert.Empty(await fixture.Db.Employees.ToListAsync());
    }

    [Fact]
    public async Task CreateAsync_rejects_future_hire_date_and_nonexistent_department()
    {
        await using var fixture = await DatabaseFixture.CreateAsync();
        var futureDate = CreateRequest();
        futureDate.HireDate = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1);
        var futureResult = await fixture.Service.CreateAsync(futureDate);

        var missingDepartment = CreateRequest();
        missingDepartment.DepartmentId = 999;
        var departmentResult = await fixture.Service.CreateAsync(missingDepartment);

        Assert.Equal(EmployeeServiceStatus.Invalid, futureResult.Status);
        Assert.Contains("HireDate", futureResult.Message);
        Assert.Equal(EmployeeServiceStatus.Invalid, departmentResult.Status);
        Assert.Contains("DepartmentId", departmentResult.Message);
        Assert.Empty(await fixture.Db.Employees.ToListAsync());
    }

    [Fact]
    public async Task CreateAsync_rejects_duplicate_email_case_insensitively()
    {
        await using var fixture = await DatabaseFixture.CreateAsync();
        Assert.Equal(EmployeeServiceStatus.Success, (await fixture.Service.CreateAsync(CreateRequest())).Status);

        var duplicate = CreateRequest();
        duplicate.Email = " ADA@EXAMPLE.COM ";
        var result = await fixture.Service.CreateAsync(duplicate);

        Assert.Equal(EmployeeServiceStatus.Conflict, result.Status);
        Assert.Contains("email", result.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Single(await fixture.Db.Employees.ToListAsync());
    }

    [Fact]
    public async Task UpdateAsync_returns_not_found_for_missing_employee()
    {
        await using var fixture = await DatabaseFixture.CreateAsync();

        var result = await fixture.Service.UpdateAsync(404, UpdateRequest());

        Assert.Equal(EmployeeServiceStatus.NotFound, result.Status);
        Assert.Null(result.Employee);
    }

    [Fact]
    public async Task UpdateAsync_rejects_duplicate_email_and_invalid_department_without_changing_employee()
    {
        await using var fixture = await DatabaseFixture.CreateAsync();
        var first = await fixture.Service.CreateAsync(CreateRequest());
        var secondRequest = CreateRequest();
        secondRequest.Email = "grace@example.com";
        var second = await fixture.Service.CreateAsync(secondRequest);
        Assert.NotNull(first.Employee);
        Assert.NotNull(second.Employee);

        var duplicateRequest = UpdateRequest();
        duplicateRequest.Email = "ada@example.com";
        var duplicate = await fixture.Service.UpdateAsync(second.Employee.Id, duplicateRequest);

        var badDepartmentRequest = UpdateRequest();
        badDepartmentRequest.DepartmentId = 999;
        var badDepartment = await fixture.Service.UpdateAsync(second.Employee.Id, badDepartmentRequest);

        Assert.Equal(EmployeeServiceStatus.Conflict, duplicate.Status);
        Assert.Equal(EmployeeServiceStatus.Invalid, badDepartment.Status);
        var unchanged = await fixture.Db.Employees.SingleAsync(item => item.Id == second.Employee.Id);
        Assert.Equal("grace@example.com", unchanged.Email);
    }

    [Fact]
    public async Task UpdateAsync_rejects_invalid_request_without_changing_employee()
    {
        await using var fixture = await DatabaseFixture.CreateAsync();
        var created = await fixture.Service.CreateAsync(CreateRequest());
        Assert.NotNull(created.Employee);
        var invalidUpdate = UpdateRequest();
        invalidUpdate.HireDate = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1);

        var result = await fixture.Service.UpdateAsync(created.Employee.Id, invalidUpdate);

        Assert.Equal(EmployeeServiceStatus.Invalid, result.Status);
        Assert.Contains("HireDate", result.Message);
        var unchanged = await fixture.Db.Employees.SingleAsync(item => item.Id == created.Employee.Id);
        Assert.Equal("ada@example.com", unchanged.Email);
        Assert.Equal("Ada", unchanged.FirstName);
    }

    [Fact]
    public async Task UpdateAsync_accepts_own_email_and_returns_updated_employee()
    {
        await using var fixture = await DatabaseFixture.CreateAsync();
        var created = await fixture.Service.CreateAsync(CreateRequest());
        Assert.NotNull(created.Employee);
        var update = UpdateRequest();
        update.Email = " ADA@EXAMPLE.COM ";

        var result = await fixture.Service.UpdateAsync(created.Employee.Id, update);

        Assert.Equal(EmployeeServiceStatus.Success, result.Status);
        Assert.NotNull(result.Employee);
        Assert.Equal("Ada Updated", result.Employee.FirstName);
        Assert.Equal("ADA@EXAMPLE.COM", result.Employee.Email);
        Assert.Equal("Engineering", result.Employee.DepartmentName);
    }

    private static EmployeeCreateRequest CreateRequest() =>
        new()
        {
            FirstName = " Ada ",
            LastName = " Lovelace ",
            Email = " ada@example.com ",
            HireDate = new DateOnly(2020, 1, 2),
            DepartmentId = 1
        };

    private static EmployeeUpdateRequest UpdateRequest() =>
        new()
        {
            FirstName = "Ada Updated",
            LastName = "Lovelace",
            Email = "ada.updated@example.com",
            HireDate = new DateOnly(2021, 2, 3),
            DepartmentId = 1
        };

    private sealed class DatabaseFixture : IAsyncDisposable
    {
        private readonly SqliteConnection connection;

        private DatabaseFixture(SqliteConnection connection, EmployeeDbContext db)
        {
            this.connection = connection;
            Db = db;
            Service = new EmployeeService(db);
        }

        public EmployeeDbContext Db { get; }
        public EmployeeService Service { get; }

        public static async Task<DatabaseFixture> CreateAsync()
        {
            var connection = new SqliteConnection("Data Source=:memory:");
            await connection.OpenAsync();
            var db = new EmployeeDbContext(
                new DbContextOptionsBuilder<EmployeeDbContext>()
                    .UseSqlite(connection)
                    .Options);
            await db.Database.EnsureCreatedAsync();
            db.Departments.Add(new Department { Name = "Engineering" });
            await db.SaveChangesAsync();
            return new DatabaseFixture(connection, db);
        }

        public async ValueTask DisposeAsync()
        {
            await Db.DisposeAsync();
            await connection.DisposeAsync();
        }
    }
}
