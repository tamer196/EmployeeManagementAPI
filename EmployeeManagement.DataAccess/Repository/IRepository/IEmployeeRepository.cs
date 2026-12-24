using EmployeeManagement.Models;
using EmployeeManagement.Models.DTO;

namespace EmployeeManagement.DataAccess.Repository.IRepository
{
    public interface IEmployeeRepository
    {
        /// <summary>One page of employees (with their projects) matching the filters, and the total number of matches.</summary>
        (List<Employee> Items, int TotalCount) Search(EmployeeListQuery query, IReadOnlyList<(string Field, bool Descending)> sort);

        /// <summary>The tracked employee with their projects, or null.</summary>
        Employee? GetEmployeeById(int id);

        List<Employee> GetEmployeesByIds(IEnumerable<int> ids);

        /// <summary>True when another employee (not <paramref name="exceptId"/>) already has this email; the match ignores case.</summary>
        bool EmailExists(string email, int? exceptId = null);

        void AddEmployee(Employee employee);

        /// <summary>Marks the employee for deletion; their assignments are deleted with them.</summary>
        void RemoveEmployee(Employee employee);
    }
}
