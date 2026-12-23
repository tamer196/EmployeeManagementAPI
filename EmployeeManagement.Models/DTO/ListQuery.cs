using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;

namespace EmployeeManagement.Models.DTO;

/// <summary>Paging, search and sort parameters shared by the list endpoints.</summary>
public class ListQuery
{
    public const int MaxPageSize = 100;

    /// <summary>1-based page number.</summary>
    [FromQuery(Name = "page")]
    [Range(1, int.MaxValue)]
    public int Page { get; set; } = 1;

    /// <summary>Items per page, 1 to 100.</summary>
    [FromQuery(Name = "pageSize")]
    [Range(1, MaxPageSize)]
    public int PageSize { get; set; } = 20;

    /// <summary>Comma-separated field names; prefix a name with <c>-</c> for descending order. <c>id</c> is always the last tie-breaker.</summary>
    [FromQuery(Name = "sort")]
    [MaxLength(200)]
    public string? Sort { get; set; }

    /// <summary>Case-insensitive "contains" search on the fixed text fields of the resource.</summary>
    [FromQuery(Name = "q")]
    [MaxLength(200)]
    public string? Q { get; set; }
}

/// <summary>Query of GET /api/employees.</summary>
public class EmployeeListQuery : ListQuery
{
    public static readonly string[] SortFields = ["name", "email", "position", "department"];

    /// <summary>Exact match on the department.</summary>
    [FromQuery(Name = "department")]
    [MaxLength(200)]
    public string? Department { get; set; }

    /// <summary>Only the members of this project.</summary>
    [FromQuery(Name = "projectId")]
    public int? ProjectId { get; set; }
}

/// <summary>Query of GET /api/projects.</summary>
public class ProjectListQuery : ListQuery
{
    public static readonly string[] SortFields = ["projectName", "projectStatus", "projectManager"];

    /// <summary>Exact match on the project status.</summary>
    [FromQuery(Name = "status")]
    [MaxLength(100)]
    public string? Status { get; set; }
}
