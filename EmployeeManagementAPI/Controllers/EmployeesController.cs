using EmployeeManagement.DataAccess.Repository;
using EmployeeManagement.DataAccess.Repository.IRepository;
using EmployeeManagement.Models;
using EmployeeManagement.Models.DTO;
using Microsoft.AspNetCore.Mvc;

namespace EmployeeManagementAPI.Controllers
{
    [Route("api/employees")]
    [ApiController]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, "application/problem+json")]
    public class EmployeesController(IUnitOfWork unitOfWork) : ControllerBase
    {
        /// <summary>Lists employees with their projects, one page at a time.</summary>
        /// <remarks>
        /// <c>q</c> matches name, email and position (case-insensitive "contains"). <c>department</c> is an exact match.
        /// <c>projectId</c> returns the members of that project. <c>sort</c> takes name, email, position or department
        /// (default name); prefix a field with <c>-</c> for descending order.
        /// </remarks>
        [HttpGet]
        [ProducesResponseType<PagedResult<EmployeeDto>>(StatusCodes.Status200OK)]
        [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
        public IActionResult GetEmployees([FromQuery] EmployeeListQuery query)
        {
            if (!SortSpec.TryParse(query.Sort, EmployeeListQuery.SortFields, "name", out var sort, out var error))
            {
                ModelState.AddModelError(nameof(query.Sort), error!);
                return ValidationProblem();
            }

            var (items, total) = unitOfWork.Employees.Search(query, sort);
            return Ok(new PagedResult<EmployeeDto>
            {
                Items = items.Select(EmployeeDto.From).ToList(),
                Page = query.Page,
                PageSize = query.PageSize,
                TotalCount = total,
            });
        }

        /// <summary>Gets one employee.</summary>
        /// <param name="id">The employee id.</param>
        [HttpGet("{id:int}")]
        [ProducesResponseType<EmployeeDto>(StatusCodes.Status200OK)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
        public IActionResult GetEmployeeById(int id)
        {
            var employee = unitOfWork.Employees.GetEmployeeById(id);
            return employee == null ? NotFound() : Ok(EmployeeDto.From(employee));
        }

        /// <summary>Creates an employee.</summary>
        [HttpPost]
        [Consumes("application/json")]
        [ProducesResponseType<EmployeeDto>(StatusCodes.Status201Created)]
        [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
        public IActionResult AddEmployee([FromBody] EmployeeRequest request)
        {
            if (unitOfWork.Employees.EmailExists(request.Email))
            {
                return DuplicateEmail();
            }

            var employee = new Employee();
            Apply(employee, request);
            unitOfWork.Employees.AddEmployee(employee);
            if (!TrySave())
            {
                return DuplicateEmail();
            }

            return Created(Url.Action(nameof(GetEmployeeById), new { id = employee.Id }), EmployeeDto.From(employee));
        }

        /// <summary>Replaces every field of an employee. Their project assignments are not changed.</summary>
        /// <param name="id">The employee id.</param>
        /// <param name="request">The new values.</param>
        [HttpPut("{id:int}")]
        [Consumes("application/json")]
        [ProducesResponseType<EmployeeDto>(StatusCodes.Status200OK)]
        [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
        public IActionResult UpdateEmployee(int id, [FromBody] EmployeeRequest request)
        {
            var employee = unitOfWork.Employees.GetEmployeeById(id);
            if (employee == null)
            {
                return NotFound();
            }

            if (unitOfWork.Employees.EmailExists(request.Email, id))
            {
                return DuplicateEmail();
            }

            Apply(employee, request);
            return TrySave() ? Ok(EmployeeDto.From(employee)) : DuplicateEmail();
        }

        /// <summary>Deletes an employee. Their project assignments are removed with them; the projects stay.</summary>
        /// <param name="id">The employee id.</param>
        [HttpDelete("{id:int}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
        public IActionResult DeleteEmployee(int id)
        {
            var employee = unitOfWork.Employees.GetEmployeeById(id);
            if (employee == null)
            {
                return NotFound();
            }

            unitOfWork.Employees.RemoveEmployee(employee);
            unitOfWork.Save();
            return NoContent();
        }

        private static void Apply(Employee employee, EmployeeRequest request)
        {
            employee.Name = request.Name;
            employee.Email = request.Email;
            employee.Position = request.Position;
            employee.Department = request.Department;
            employee.Phone = request.Phone;
        }

        private bool TrySave()
        {
            try
            {
                unitOfWork.Save();
                return true;
            }
            catch (DuplicateEmailException)
            {
                // Two requests with the same email raced past the check above; the unique index decided.
                return false;
            }
        }

        private ObjectResult DuplicateEmail() =>
            Problem(title: "Duplicate email", detail: "Another employee already has this email.", statusCode: StatusCodes.Status409Conflict);
    }
}
