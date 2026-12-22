using System.ComponentModel.DataAnnotations;

namespace EmployeeManagement.Models.DTO;

/// <summary>Body of POST /api/Projects. Unknown properties (for example id or employees) are ignored.</summary>
public class CreateProjectRequest
{
    [MaxLength(200)]
    public string ProjectName { get; set; } = string.Empty;

    public int ProjectVersion { get; set; }

    [MaxLength(2000)]
    public string ProjectDescription { get; set; } = string.Empty;

    [MaxLength(100)]
    public string ProjectStatus { get; set; } = string.Empty;

    [MaxLength(200)]
    public string ProjectManager { get; set; } = string.Empty;
}
