using EmployeeManagement.DataAccess.Repository.IRepository;
using EmployeeManagement.Models;
using EmployeeManagement.Models.DTO;
using Microsoft.AspNetCore.Mvc;

namespace EmployeeManagementAPI.Controllers
{
    [Route("api/projects")]
    [ApiController]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, "application/problem+json")]
    public class ProjectsController(IUnitOfWork unitOfWork) : ControllerBase
    {
        /// <summary>Lists projects, one page at a time.</summary>
        /// <remarks>
        /// <c>q</c> matches project name, description and manager (case-insensitive "contains"). <c>status</c> is an exact match.
        /// <c>sort</c> takes projectName, projectStatus or projectManager (default projectName); prefix a field with <c>-</c> for descending order.
        /// </remarks>
        [HttpGet]
        [ProducesResponseType<PagedResult<ProjectDto>>(StatusCodes.Status200OK)]
        [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
        public IActionResult GetProjects([FromQuery] ProjectListQuery query)
        {
            if (!SortSpec.TryParse(query.Sort, ProjectListQuery.SortFields, "projectName", out var sort, out var error))
            {
                ModelState.AddModelError(nameof(query.Sort), error!);
                return ValidationProblem();
            }

            var (items, total) = unitOfWork.Projects.Search(query, sort);
            return Ok(new PagedResult<ProjectDto>
            {
                Items = items.Select(ProjectDto.From).ToList(),
                Page = query.Page,
                PageSize = query.PageSize,
                TotalCount = total,
            });
        }

        /// <summary>Gets one project. Its members are listed by GET /api/employees?projectId=.</summary>
        /// <param name="id">The project id.</param>
        [HttpGet("{id:int}")]
        [ProducesResponseType<ProjectDto>(StatusCodes.Status200OK)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
        public IActionResult GetProjectById(int id)
        {
            var project = unitOfWork.Projects.GetProjectById(id);
            return project == null ? NotFound() : Ok(ProjectDto.From(project));
        }

        /// <summary>Creates a project.</summary>
        [HttpPost]
        [Consumes("application/json")]
        [ProducesResponseType<ProjectDto>(StatusCodes.Status201Created)]
        [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
        public IActionResult AddProject([FromBody] ProjectRequest request)
        {
            var project = new Project();
            Apply(project, request);
            unitOfWork.Projects.AddProject(project);
            unitOfWork.Save();
            return Created(Url.Action(nameof(GetProjectById), new { id = project.Id }), ProjectDto.From(project));
        }

        /// <summary>Replaces every field of a project. Its members are not changed.</summary>
        /// <param name="id">The project id.</param>
        /// <param name="request">The new values.</param>
        [HttpPut("{id:int}")]
        [Consumes("application/json")]
        [ProducesResponseType<ProjectDto>(StatusCodes.Status200OK)]
        [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
        public IActionResult UpdateProject(int id, [FromBody] ProjectRequest request)
        {
            var project = unitOfWork.Projects.GetProjectById(id);
            if (project == null)
            {
                return NotFound();
            }

            Apply(project, request);
            unitOfWork.Save();
            return Ok(ProjectDto.From(project));
        }

        /// <summary>Deletes a project. Its assignments are removed with it; the employees stay.</summary>
        /// <param name="id">The project id.</param>
        [HttpDelete("{id:int}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
        public IActionResult DeleteProject(int id)
        {
            var project = unitOfWork.Projects.GetProjectById(id);
            if (project == null)
            {
                return NotFound();
            }

            unitOfWork.Projects.RemoveProject(project);
            unitOfWork.Save();
            return NoContent();
        }

        /// <summary>Assigns employees to a project: all or nothing.</summary>
        /// <remarks>Idempotent: employees that are already assigned stay assigned. Duplicate ids are ignored.</remarks>
        /// <param name="id">The project id.</param>
        /// <param name="request">1 to 100 employee ids.</param>
        [HttpPost("{id:int}/assignments")]
        [Consumes("application/json")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
        public IActionResult AssignEmployees(int id, [FromBody] AssignEmployeesRequest request)
        {
            var project = unitOfWork.Projects.GetProjectById(id);
            if (project == null)
            {
                return NotFound();
            }

            var wanted = request.EmployeeIds.Distinct().ToList();
            var employees = unitOfWork.Employees.GetEmployeesByIds(wanted);
            var unknown = wanted.Except(employees.Select(e => e.Id)).Order().ToList();
            if (unknown.Count > 0)
            {
                return Problem(
                    title: "Not Found",
                    detail: $"Unknown employee ids: {string.Join(", ", unknown)}. No assignments were changed.",
                    statusCode: StatusCodes.Status404NotFound);
            }

            var assigned = project.Employees.Select(e => e.Id).ToHashSet();
            foreach (var employee in employees.Where(e => !assigned.Contains(e.Id)))
            {
                project.Employees.Add(employee);
            }

            unitOfWork.Save();
            return NoContent();
        }

        /// <summary>Removes one employee from a project.</summary>
        /// <remarks>Idempotent: an employee who is not assigned also returns 204.</remarks>
        /// <param name="id">The project id.</param>
        /// <param name="employeeId">The employee id.</param>
        [HttpDelete("{id:int}/assignments/{employeeId:int}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
        public IActionResult UnassignEmployee(int id, int employeeId)
        {
            var project = unitOfWork.Projects.GetProjectById(id);
            if (project == null || unitOfWork.Employees.GetEmployeeById(employeeId) == null)
            {
                return NotFound();
            }

            var member = project.Employees.FirstOrDefault(e => e.Id == employeeId);
            if (member != null)
            {
                project.Employees.Remove(member);
                unitOfWork.Save();
            }

            return NoContent();
        }

        private static void Apply(Project project, ProjectRequest request)
        {
            project.ProjectName = request.ProjectName;
            project.ProjectVersion = request.ProjectVersion;
            project.ProjectDescription = request.ProjectDescription;
            project.ProjectStatus = request.ProjectStatus;
            project.ProjectManager = request.ProjectManager;
        }
    }
}
