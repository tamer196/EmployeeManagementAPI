using EmployeeManagement.DataAccess.Data;
using EmployeeManagement.DataAccess.Repository.IRepository;
using EmployeeManagement.Models;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagement.DataAccess.Repository
{
    public class EmployeeRepository : IEmployeeRepository
    {
        private readonly ApplicationDbContext _db;

        public EmployeeRepository(ApplicationDbContext db)
        {
            _db = db;
        }

        public IEnumerable<Employee> GetAllEmployees()
        {
            return _db.Employee.Include(e => e.Projects).ToList();
        }

        public Employee? GetEmployeeById(int id)
        {
            return _db.Employee.Include(e => e.Projects).FirstOrDefault(e => e.Id == id);
        }

        public void AddEmployee(Employee employee)
        {
            _db.Employee.Add(employee);
        }

        /// <summary>Links the employee to the given projects, ignoring projects that are already linked or unknown. Returns false when the employee does not exist.</summary>
        public bool AssignEmployeeToProjects(int employeeId, List<int> projectIds)
        {
            var employee = _db.Employee.Include(e => e.Projects).FirstOrDefault(e => e.Id == employeeId);
            if (employee == null)
            {
                return false;
            }

            var alreadyLinked = employee.Projects.Select(p => p.Id).ToHashSet();
            var toLink = _db.Project.Where(p => projectIds.Contains(p.Id)).ToList()
                .Where(p => !alreadyLinked.Contains(p.Id));
            foreach (var project in toLink)
            {
                employee.Projects.Add(project);
            }

            return true;
        }
    }
}
