namespace EmployeeManagementApi.Models;

public sealed class Employee
{
    public int Id { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public DateOnly HireDate { get; set; }
    public int DepartmentId { get; set; }
    public Department Department { get; set; } = null!;
}
