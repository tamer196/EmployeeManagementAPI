using EmployeeManagement.DataAccess.Data;
using EmployeeManagement.DataAccess.Repository;
using EmployeeManagement.Models;
using EmployeeManagement.Models.DTO;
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

    private static readonly (string Field, bool Descending)[] ByName = [("name", false)];

    [Fact]
    public void AddEmployee_then_Save_persists_the_employee()
    {
        var uow = new UnitOfWork(_db);

        uow.Employees.AddEmployee(NewEmployee("Grace Hopper"));
        uow.Save();

        var (items, total) = uow.Employees.Search(new EmployeeListQuery(), ByName);
        Assert.Equal(1, total);
        Assert.Equal("Grace Hopper", Assert.Single(items).Name);
    }

    [Fact]
    public void GetEmployeeById_returns_null_for_an_unknown_id()
    {
        var uow = new UnitOfWork(_db);

        Assert.Null(uow.Employees.GetEmployeeById(404));
    }

    [Fact]
    public void Search_pages_after_sorting_and_reports_the_total()
    {
        var uow = new UnitOfWork(_db);
        foreach (var name in new[] { "Cy", "Ann", "Bo", "Di" })
        {
            uow.Employees.AddEmployee(NewEmployee(name));
        }

        uow.Save();

        var (items, total) = uow.Employees.Search(new EmployeeListQuery { Page = 2, PageSize = 3 }, [("name", true)]);

        Assert.Equal(4, total);
        Assert.Equal(["Ann"], items.Select(e => e.Name));
    }

    // SQLite compares text case-sensitively; the case-insensitive search is covered against SQL Server in EmployeesApiTests.
    [Fact]
    public void Search_filters_by_text_department_and_project()
    {
        var uow = new UnitOfWork(_db);
        var atlas = NewProject("Atlas");
        var ann = NewEmployee("Ann");
        var annie = NewEmployee("Annie");
        annie.Department = "Sales";
        ann.Projects.Add(atlas);
        uow.Employees.AddEmployee(ann);
        uow.Employees.AddEmployee(annie);
        uow.Employees.AddEmployee(NewEmployee("Bo"));
        uow.Save();

        Assert.Equal(2, uow.Employees.Search(new EmployeeListQuery { Q = "Ann" }, ByName).TotalCount);
        Assert.Equal("Annie", Assert.Single(uow.Employees.Search(new EmployeeListQuery { Q = "Ann", Department = "Sales" }, ByName).Items).Name);
        Assert.Equal("Ann", Assert.Single(uow.Employees.Search(new EmployeeListQuery { ProjectId = atlas.Id }, ByName).Items).Name);
    }

    [Fact]
    public void EmailExists_ignores_the_excluded_employee()
    {
        var uow = new UnitOfWork(_db);
        var employee = NewEmployee("Grace Hopper");
        uow.Employees.AddEmployee(employee);
        uow.Save();

        Assert.True(uow.Employees.EmailExists(employee.Email));
        Assert.False(uow.Employees.EmailExists(employee.Email, employee.Id));
        Assert.False(uow.Employees.EmailExists("nobody@example.test"));
    }

    [Fact]
    public void RemoveEmployee_deletes_the_assignments_but_not_the_projects()
    {
        var uow = new UnitOfWork(_db);
        var employee = NewEmployee("Linus Example");
        var project = NewProject("Atlas");
        employee.Projects.Add(project);
        uow.Employees.AddEmployee(employee);
        uow.Save();

        uow.Employees.RemoveEmployee(uow.Employees.GetEmployeeById(employee.Id)!);
        uow.Save();

        Assert.Null(uow.Employees.GetEmployeeById(employee.Id));
        Assert.Empty(uow.Projects.GetProjectById(project.Id)!.Employees);
    }

    [Fact]
    public void RemoveProject_deletes_the_assignments_but_not_the_employees()
    {
        var uow = new UnitOfWork(_db);
        var employee = NewEmployee("Linus Example");
        var project = NewProject("Atlas");
        employee.Projects.Add(project);
        uow.Employees.AddEmployee(employee);
        uow.Save();

        uow.Projects.RemoveProject(uow.Projects.GetProjectById(project.Id)!);
        uow.Save();

        Assert.Null(uow.Projects.GetProjectById(project.Id));
        Assert.Empty(uow.Employees.GetEmployeeById(employee.Id)!.Projects);
    }
}
