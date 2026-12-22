using EmployeeManagement.DataAccess.Repository.IRepository;
using EmployeeManagement.Models;
using EmployeeManagement.Models.DTO;
using Microsoft.AspNetCore.Mvc;

namespace EmployeeManagementAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, "application/problem+json")]
    public class ProjectsController(IUnitOfWork unitOfWork) : ControllerBase
    {
        /// <summary>Creates a project.</summary>
        [HttpPost]
        [Consumes("application/json")]
        [ProducesResponseType<ProjectDto>(StatusCodes.Status200OK)]
        [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
        public IActionResult AddProject([FromBody] CreateProjectRequest request)
        {
            var project = new Project
            {
                ProjectName = request.ProjectName,
                ProjectVersion = request.ProjectVersion,
                ProjectDescription = request.ProjectDescription,
                ProjectStatus = request.ProjectStatus,
                ProjectManager = request.ProjectManager,
            };
            unitOfWork.Projects.AddProject(project);
            unitOfWork.Save();
            return Ok(ToDto(project));
        }

        /// <summary>Lists all projects.</summary>
        [HttpGet]
        [ProducesResponseType<List<ProjectDto>>(StatusCodes.Status200OK)]
        public IActionResult GetAllProjects()
        {
            return Ok(unitOfWork.Projects.GetAllProjects().Select(ToDto).ToList());
        }

        private static ProjectDto ToDto(Project p) => new()
        {
            Id = p.Id,
            ProjectName = p.ProjectName,
            ProjectVersion = p.ProjectVersion,
            ProjectDescription = p.ProjectDescription,
            ProjectStatus = p.ProjectStatus,
            ProjectManager = p.ProjectManager,
        };
    }
}
