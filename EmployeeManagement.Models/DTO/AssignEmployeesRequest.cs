using System.ComponentModel.DataAnnotations;

namespace EmployeeManagement.Models.DTO;

/// <summary>Body of POST /api/projects/{id}/assignments: 1 to 100 employee ids; duplicates are ignored.</summary>
public class AssignEmployeesRequest
{
    [Required]
    [MinLength(1)]
    [MaxLength(100)]
    public List<int> EmployeeIds { get; set; } = [];
}
