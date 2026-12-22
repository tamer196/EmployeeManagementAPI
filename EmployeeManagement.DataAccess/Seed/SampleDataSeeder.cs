using EmployeeManagement.DataAccess.Data;
using EmployeeManagement.Models;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagement.DataAccess.Seed;

/// <summary>
/// Inserts invented sample data (no real people) once. Running it again is a no-op,
/// so a container can seed on every start without creating duplicates.
/// </summary>
public static class SampleDataSeeder
{
    private static readonly string[] FirstNames =
    [
        "Amira", "Bruno", "Chloe", "Dmitri", "Elena", "Farid", "Greta", "Hugo", "Ines", "Jamal",
        "Katya", "Liam", "Mina", "Noah", "Olga", "Pablo", "Quinn", "Rosa", "Sven", "Tara",
        "Umar", "Vera", "Wen", "Xavier", "Yuki", "Zane",
    ];

    private static readonly string[] LastNames =
    [
        "Alder", "Bishop", "Castell", "Dalton", "Ellery", "Fairley", "Garrick", "Holloway", "Ivers",
        "Jarrow", "Kestrel", "Lindqvist", "Marlowe", "Norwood", "Ostrander", "Pemberton", "Quill", "Rowan",
    ];

    private static readonly (string Department, string[] Positions)[] Departments =
    [
        ("Engineering", ["Software Engineer", "Senior Software Engineer", "Tech Lead"]),
        ("Product", ["Product Manager", "Business Analyst"]),
        ("Design", ["UX Designer", "UI Designer"]),
        ("Quality Assurance", ["QA Engineer", "Test Automation Engineer"]),
        ("Human Resources", ["HR Partner", "Recruiter"]),
        ("Finance", ["Accountant", "Financial Analyst"]),
        ("Sales", ["Account Executive", "Sales Manager"]),
        ("Operations", ["Operations Coordinator", "DevOps Engineer"]),
    ];

    private static readonly (string Name, string Description, string Status, string Manager)[] Projects =
    [
        ("Atlas", "Customer portal rebuild", "Active", "Chloe Dalton"),
        ("Borealis", "Data warehouse migration", "Active", "Hugo Holloway"),
        ("Cinder", "Mobile expense reporting", "Planning", "Mina Marlowe"),
        ("Delta", "Payroll automation", "Active", "Rosa Rowan"),
        ("Ember", "Recruitment pipeline tooling", "On hold", "Ines Ivers"),
        ("Fjord", "Internal knowledge base", "Completed", "Noah Norwood"),
        ("Granite", "Security hardening programme", "Active", "Bruno Bishop"),
        ("Harbor", "Partner integration gateway", "Planning", "Elena Ellery"),
        ("Iris", "Analytics dashboards", "Active", "Tara Pemberton"),
        ("Juniper", "Onboarding experience", "Completed", "Katya Kestrel"),
    ];

    public const int EmployeeCount = 36;

    public static async Task<bool> SeedAsync(ApplicationDbContext db, CancellationToken cancellationToken = default)
    {
        if (await db.Employee.AnyAsync(cancellationToken) || await db.Project.AnyAsync(cancellationToken))
        {
            return false;
        }

        var projects = Projects
            .Select(p => new Project
            {
                ProjectName = p.Name,
                ProjectVersion = 1,
                ProjectDescription = p.Description,
                ProjectStatus = p.Status,
                ProjectManager = p.Manager,
            })
            .ToList();

        var employees = new List<Employee>(EmployeeCount);
        for (var i = 0; i < EmployeeCount; i++)
        {
            var first = FirstNames[i % FirstNames.Length];
            var last = LastNames[(i * 7 + i / FirstNames.Length) % LastNames.Length];
            var (department, positions) = Departments[i % Departments.Length];
            employees.Add(new Employee
            {
                Name = $"{first} {last}",
                // example.test is a reserved TLD: these addresses can never reach a real person.
                Email = $"{first}.{last}.{i + 1}@example.test".ToLowerInvariant(),
                Position = positions[(i / Departments.Length) % positions.Length],
                Department = department,
                Phone = $"+1-555-01{i:D2}",
                Projects = [projects[i % projects.Count], projects[(i * 3 + 1) % projects.Count]],
            });
        }

        db.Project.AddRange(projects);
        db.Employee.AddRange(employees);
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }
}
