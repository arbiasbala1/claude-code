using System.ComponentModel.DataAnnotations;

namespace EmployeeManagementApi.DTOs;

public sealed class DepartmentCreateRequest
{
    [Required]
    [StringLength(100, MinimumLength = 1)]
    public string Name { get; set; } = string.Empty;
}

public sealed class DepartmentUpdateRequest
{
    [Required]
    [StringLength(100, MinimumLength = 1)]
    public string Name { get; set; } = string.Empty;
}

public sealed class DepartmentResponse
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public int EmployeeCount { get; init; }
}
