using EmployeeManagement.DataAccess.Data;
using EmployeeManagement.DataAccess.Repository;
using EmployeeManagement.Models;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagement.Tests;

public sealed class EmployeeRepositoryTests : IDisposable
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    private readonly ApplicationDbContext _db;

    public EmployeeRepositoryTests()
    {
        _connection.Open();
        var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(_connection).Options;
        _db = new ApplicationDbContext(options);
        _db.Database.EnsureCreated();
    }

    public void Dispose()
    {
        _db.Dispose();
        _connection.Dispose();
    }

    private static Employee NewEmployee(string name) => new()
    {
        Name = name,
        Email = $"{name.ToLowerInvariant().Replace(' ', '.')}@example.test",
        Position = "Engineer",
        Department = "Engineering",
        Phone = "555-0100",
    };

    private static Project NewProject(string name) => new()
    {
        ProjectName = name,
        ProjectVersion = 1,
        ProjectDescription = "Invented project",
        ProjectStatus = "Active",
        ProjectManager = "Ada Example",
    };

    [Fact]
    public void AddEmployee_then_Save_persists_the_employee()
    {
        var uow = new UnitOfWork(_db);

        uow.Employees.AddEmployee(NewEmployee("Grace Hopper"));
        uow.Save();

        var all = uow.Employees.GetAllEmployees().ToList();
        var employee = Assert.Single(all);
        Assert.Equal("Grace Hopper", employee.Name);
    }

    [Fact]
    public void GetEmployeeById_returns_null_for_an_unknown_id()
    {
        var uow = new UnitOfWork(_db);

        Assert.Null(uow.Employees.GetEmployeeById(404));
    }

    [Fact]
    public void AssignEmployeeToProjects_links_only_the_requested_projects()
    {
        var uow = new UnitOfWork(_db);
        var employee = NewEmployee("Linus Example");
        var wanted = NewProject("Atlas");
        var other = NewProject("Borealis");
        uow.Employees.AddEmployee(employee);
        uow.Projects.AddProject(wanted);
        uow.Projects.AddProject(other);
        uow.Save();

        uow.Employees.AssignEmployeeToProjects(employee.Id, [wanted.Id]);
        uow.Save();

        var loaded = uow.Employees.GetEmployeeById(employee.Id);
        Assert.NotNull(loaded);
        var project = Assert.Single(loaded.Projects);
        Assert.Equal("Atlas", project.ProjectName);
    }

    [Fact]
    public void AssignEmployeeToProjects_reports_an_unknown_employee_and_links_nothing()
    {
        var uow = new UnitOfWork(_db);
        var employee = NewEmployee("Linus Example");
        var project = NewProject("Atlas");
        uow.Employees.AddEmployee(employee);
        uow.Projects.AddProject(project);
        uow.Save();

        var found = uow.Employees.AssignEmployeeToProjects(999, [project.Id]);
        uow.Save();

        Assert.False(found);
        Assert.Empty(uow.Employees.GetEmployeeById(employee.Id)!.Projects);
        Assert.Single(uow.Employees.GetAllEmployees());
    }

    [Fact]
    public void AssignEmployeeToProjects_twice_does_not_duplicate_the_link()
    {
        var uow = new UnitOfWork(_db);
        var employee = NewEmployee("Linus Example");
        var project = NewProject("Atlas");
        uow.Employees.AddEmployee(employee);
        uow.Projects.AddProject(project);
        uow.Save();

        Assert.True(uow.Employees.AssignEmployeeToProjects(employee.Id, [project.Id]));
        uow.Save();
        Assert.True(uow.Employees.AssignEmployeeToProjects(employee.Id, [project.Id, 12345]));
        uow.Save();

        Assert.Single(uow.Employees.GetEmployeeById(employee.Id)!.Projects);
    }
}
