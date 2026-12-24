using System.Linq.Expressions;
using EmployeeManagement.DataAccess.Data;
using EmployeeManagement.DataAccess.Repository.IRepository;
using EmployeeManagement.Models;
using EmployeeManagement.Models.DTO;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagement.DataAccess.Repository
{
    public class ProjectRepository : IProjectRepository
    {
        private static readonly Dictionary<string, Expression<Func<Project, string>>> SortKeys = new(StringComparer.OrdinalIgnoreCase)
        {
            ["projectName"] = p => p.ProjectName,
            ["projectStatus"] = p => p.ProjectStatus,
            ["projectManager"] = p => p.ProjectManager,
        };

        private readonly ApplicationDbContext _db;

        public ProjectRepository(ApplicationDbContext db)
        {
            _db = db;
        }

        public (List<Project> Items, int TotalCount) Search(ProjectListQuery query, IReadOnlyList<(string Field, bool Descending)> sort)
        {
            var projects = _db.Project.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(query.Q))
            {
                var q = query.Q.Trim();
                projects = projects.Where(p => p.ProjectName.Contains(q) || p.ProjectDescription.Contains(q) || p.ProjectManager.Contains(q));
            }

            if (!string.IsNullOrWhiteSpace(query.Status))
            {
                var status = query.Status;
                projects = projects.Where(p => p.ProjectStatus == status);
            }

            var total = projects.Count();
            var items = Paging.Apply(projects, sort, SortKeys, p => p.Id, query.Page, query.PageSize).ToList();
            return (items, total);
        }

        public Project? GetProjectById(int id)
        {
            return _db.Project.Include(p => p.Employees).FirstOrDefault(p => p.Id == id);
        }

        public void AddProject(Project project)
        {
            _db.Project.Add(project);
        }

        public void RemoveProject(Project project)
        {
            _db.Project.Remove(project);
        }
    }
}
