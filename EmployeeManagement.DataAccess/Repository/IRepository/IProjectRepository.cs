using EmployeeManagement.Models;
using EmployeeManagement.Models.DTO;

namespace EmployeeManagement.DataAccess.Repository.IRepository
{
    public interface IProjectRepository
    {
        /// <summary>One page of projects matching the filters, and the total number of matches.</summary>
        (List<Project> Items, int TotalCount) Search(ProjectListQuery query, IReadOnlyList<(string Field, bool Descending)> sort);

        /// <summary>The tracked project with its employees, or null.</summary>
        Project? GetProjectById(int id);

        void AddProject(Project project);

        /// <summary>Marks the project for deletion; its assignments are deleted with it.</summary>
        void RemoveProject(Project project);
    }
}
