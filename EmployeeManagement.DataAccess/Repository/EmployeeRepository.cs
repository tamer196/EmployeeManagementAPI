using System.Linq.Expressions;
using EmployeeManagement.DataAccess.Data;
using EmployeeManagement.DataAccess.Repository.IRepository;
using EmployeeManagement.Models;
using EmployeeManagement.Models.DTO;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagement.DataAccess.Repository
{
    public class EmployeeRepository : IEmployeeRepository
    {
        private static readonly Dictionary<string, Expression<Func<Employee, string>>> SortKeys = new(StringComparer.OrdinalIgnoreCase)
        {
            ["name"] = e => e.Name,
            ["email"] = e => e.Email,
            ["position"] = e => e.Position,
            ["department"] = e => e.Department,
        };

        private readonly ApplicationDbContext _db;

        public EmployeeRepository(ApplicationDbContext db)
        {
            _db = db;
        }

        public (List<Employee> Items, int TotalCount) Search(EmployeeListQuery query, IReadOnlyList<(string Field, bool Descending)> sort)
        {
            var employees = _db.Employee.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(query.Q))
            {
                var q = query.Q.Trim();
                employees = employees.Where(e => e.Name.Contains(q) || e.Email.Contains(q) || e.Position.Contains(q));
            }

            if (!string.IsNullOrWhiteSpace(query.Department))
            {
                var department = query.Department;
                employees = employees.Where(e => e.Department == department);
            }

            if (query.ProjectId is { } projectId)
            {
                employees = employees.Where(e => e.Projects.Any(p => p.Id == projectId));
            }

            var total = employees.Count();
            var items = Paging.Apply(employees, sort, SortKeys, e => e.Id, query.Page, query.PageSize)
                .Include(e => e.Projects)
                .ToList();
            return (items, total);
        }

        public Employee? GetEmployeeById(int id)
        {
            return _db.Employee.Include(e => e.Projects).FirstOrDefault(e => e.Id == id);
        }

        public List<Employee> GetEmployeesByIds(IEnumerable<int> ids)
        {
            var wanted = ids.Distinct().ToList();
            return _db.Employee.Where(e => wanted.Contains(e.Id)).ToList();
        }

        public bool EmailExists(string email, int? exceptId = null)
        {
            // The column collation (case-insensitive by default) decides how emails compare, the same as the unique index.
            return _db.Employee.Any(e => e.Email == email && e.Id != exceptId);
        }

        public void AddEmployee(Employee employee)
        {
            _db.Employee.Add(employee);
        }

        public void RemoveEmployee(Employee employee)
        {
            _db.Employee.Remove(employee);
        }
    }
}
