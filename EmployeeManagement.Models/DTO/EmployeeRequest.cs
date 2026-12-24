using System.ComponentModel.DataAnnotations;

namespace EmployeeManagement.Models.DTO;

/// <summary>
/// Body of POST /api/employees and PUT /api/employees/{id}; PUT replaces every field.
/// Unknown properties (for example id or projects) are ignored.
/// </summary>
public class EmployeeRequest
{
    [Required(AllowEmptyStrings = false)]
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [Required(AllowEmptyStrings = false)]
    [MaxLength(320)]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [MaxLength(200)]
    public string Position { get; set; } = string.Empty;

    [MaxLength(200)]
    public string Department { get; set; } = string.Empty;

    [MaxLength(50)]
    public string Phone { get; set; } = string.Empty;
}
