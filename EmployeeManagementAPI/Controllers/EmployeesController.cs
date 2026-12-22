using EmployeeManagement.DataAccess.Repository.IRepository;
using EmployeeManagement.Models;
using EmployeeManagement.Models.DTO;
using Microsoft.AspNetCore.Mvc;

namespace EmployeeManagementAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, "application/problem+json")]
    public class EmployeesController(IUnitOfWork unitOfWork) : ControllerBase
    {
        /// <summary>Lists all employees with the id and name of their projects.</summary>
        [HttpGet]
        [ProducesResponseType<List<EmployeeDto>>(StatusCodes.Status200OK)]
        public IActionResult GetAllEmployees()
        {
            var employees = unitOfWork.Employees.GetAllEmployees().Select(ToDto).ToList();
            return Ok(employees);
        }

        /// <summary>Gets one employee.</summary>
        /// <param name="id">The employee id.</param>
        [HttpGet("{id:int}")]
        [ProducesResponseType<EmployeeDto>(StatusCodes.Status200OK)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
        public IActionResult GetEmployeeById(int id)
        {
            var employee = unitOfWork.Employees.GetEmployeeById(id);
            return employee == null ? NotFound() : Ok(ToDto(employee));
        }

        /// <summary>Creates an employee.</summary>
        [HttpPost]
        [Consumes("application/json")]
        [ProducesResponseType<EmployeeDto>(StatusCodes.Status200OK)]
        [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
        public IActionResult AddEmployee([FromBody] CreateEmployeeRequest request)
        {
            var employee = new Employee
            {
                Name = request.Name,
                Email = request.Email,
                Position = request.Position,
                Department = request.Department,
                Phone = request.Phone,
            };
            unitOfWork.Employees.AddEmployee(employee);
            unitOfWork.Save();
            return Ok(ToDto(employee));
        }

        /// <summary>Links an employee to projects. Projects that are already linked or unknown are ignored.</summary>
        /// <param name="employeeId">The employee id.</param>
        /// <param name="projectIds">The ids of the projects to link.</param>
        [HttpPost("assignEmployeesOnProjects")]
        [Consumes("application/json")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
        public IActionResult AssignEmployeeToProjects(int employeeId, [FromBody] List<int> projectIds)
        {
            if (!unitOfWork.Employees.AssignEmployeeToProjects(employeeId, projectIds))
            {
                return NotFound();
            }

            unitOfWork.Save();
            return Ok();
        }

        private static EmployeeDto ToDto(Employee e) => new()
        {
            Id = e.Id,
            Name = e.Name,
            Email = e.Email,
            Position = e.Position,
            Department = e.Department,
            Phone = e.Phone,
            Projects = e.Projects.Select(p => new ProjectDto { Id = p.Id, ProjectName = p.ProjectName }).ToList(),
        };
    }
}
