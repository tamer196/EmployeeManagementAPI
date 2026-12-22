using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EmployeeManagement.Models.DTO;

namespace EmployeeManagement.Tests;

[Collection("sql")]
public sealed class ApiIntegrationTests(SqlServerFixture sql)
{
    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;

    // Port 1 refuses connections immediately; the short timeout keeps the "database down" tests fast.
    private const string UnreachableDatabase =
        "Server=127.0.0.1,1;Database=Down;User Id=sa;Password=Not-A-Real-Passw0rd;Connect Timeout=2;TrustServerCertificate=True";

    [Fact]
    public async Task Health_endpoints_return_200_when_the_database_is_up()
    {
        await using var factory = new ApiFactory(sql.NewDatabaseConnectionString(), migrate: true);
        using var client = factory.CreateClient();

        foreach (var path in new[] { "/health/live", "/health/ready", "/health" })
        {
            var response = await client.GetAsync(path, Ct);
            Assert.True(response.StatusCode == HttpStatusCode.OK, $"{path} returned {(int)response.StatusCode}");
        }
    }

    [Fact]
    public async Task Health_fails_when_the_database_is_down_but_liveness_stays_up()
    {
        await using var factory = new ApiFactory(UnreachableDatabase);
        using var client = factory.CreateClient();

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/health/live", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await client.GetAsync("/health", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await client.GetAsync("/health/ready", Ct)).StatusCode);
    }

    [Fact]
    public async Task Startup_applies_migrations_and_seeds_once()
    {
        var connection = sql.NewDatabaseConnectionString();

        var (employees, projects, departments) = await CountAsync(connection);
        Assert.True(employees >= 30, $"expected >= 30 employees, got {employees}");
        Assert.True(projects >= 8, $"expected >= 8 projects, got {projects}");
        Assert.True(departments >= 3, $"expected several departments, got {departments}");

        // A second start against the same database must not duplicate anything.
        var second = await CountAsync(connection);
        Assert.Equal((employees, projects, departments), second);
    }

    private static async Task<(int Employees, int Projects, int Departments)> CountAsync(string connection)
    {
        await using var factory = new ApiFactory(connection, migrate: true, seed: true);
        using var client = factory.CreateClient();
        var employees = await client.GetFromJsonAsync<List<EmployeeDto>>("/api/Employees", Ct);
        var projects = await client.GetFromJsonAsync<List<ProjectDto>>("/api/Projects", Ct);
        Assert.NotNull(employees);
        Assert.NotNull(projects);
        return (employees.Count, projects.Count, employees.Select(e => e.Department).Distinct().Count());
    }

    [Fact]
    public async Task Employee_can_be_created_read_and_assigned_to_projects_idempotently()
    {
        await using var factory = new ApiFactory(sql.NewDatabaseConnectionString(), migrate: true);
        using var client = factory.CreateClient();

        var project = await PostAsync<ProjectDto>(client, "/api/Projects", new
        {
            projectName = "Atlas",
            projectVersion = 1,
            projectDescription = "Invented",
            projectStatus = "Active",
            projectManager = "Ada Example",
        });
        var created = await PostAsync<EmployeeDto>(client, "/api/Employees", new
        {
            name = "Grace Example",
            email = "grace@example.test",
            position = "Engineer",
            department = "Engineering",
            phone = "555-0100",
        });
        Assert.True(created.Id > 0);

        for (var i = 0; i < 2; i++)
        {
            var assign = await client.PostAsJsonAsync($"/api/Employees/assignEmployeesOnProjects?employeeId={created.Id}", new[] { project.Id }, Ct);
            Assert.Equal(HttpStatusCode.OK, assign.StatusCode);
        }

        var loaded = await client.GetFromJsonAsync<EmployeeDto>($"/api/Employees/{created.Id}", Ct);
        Assert.NotNull(loaded);
        Assert.Equal("Grace Example", loaded.Name);
        var linked = Assert.Single(loaded.Projects);
        Assert.Equal(project.Id, linked.Id);
    }

    [Fact]
    public async Task Invalid_body_returns_a_400_validation_problem()
    {
        await using var factory = new ApiFactory(sql.NewDatabaseConnectionString(), migrate: true);
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/Employees", new { name = "No Email", position = "x", department = "y", phone = "1", email = "not-an-email" }, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(Ct));
        Assert.True(json.RootElement.GetProperty("errors").TryGetProperty("Email", out _));
    }

    [Fact]
    public async Task Unknown_employee_returns_404_problem_details_and_changes_nothing()
    {
        await using var factory = new ApiFactory(sql.NewDatabaseConnectionString(), migrate: true);
        using var client = factory.CreateClient();
        var project = await PostAsync<ProjectDto>(client, "/api/Projects", new
        {
            projectName = "Atlas",
            projectVersion = 1,
            projectDescription = "Invented",
            projectStatus = "Active",
            projectManager = "Ada Example",
        });

        var get = await client.GetAsync("/api/Employees/999", Ct);
        var assign = await client.PostAsJsonAsync("/api/Employees/assignEmployeesOnProjects?employeeId=999", new[] { project.Id }, Ct);

        Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);
        Assert.Equal("application/problem+json", get.Content.Headers.ContentType?.MediaType);
        Assert.Equal(HttpStatusCode.NotFound, assign.StatusCode);
        var employees = await client.GetFromJsonAsync<List<EmployeeDto>>("/api/Employees", Ct);
        Assert.Empty(employees!);
    }

    [Fact]
    public async Task Server_errors_are_problem_details_that_leak_nothing()
    {
        await using var factory = new ApiFactory(UnreachableDatabase);
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/Employees", Ct);

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var body = await response.Content.ReadAsStringAsync(Ct);
        Assert.DoesNotContain("Not-A-Real-Passw0rd", body, StringComparison.Ordinal);
        Assert.DoesNotContain("127.0.0.1", body, StringComparison.Ordinal);
        Assert.DoesNotContain("SqlException", body, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("http://localhost:4200", true)]
    [InlineData("https://evil.example", false)]
    public async Task Cors_allows_only_the_configured_origins(string origin, bool allowed)
    {
        await using var factory = new ApiFactory(UnreachableDatabase, corsOrigins: "http://localhost:4200, http://localhost:3030");
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/health/live");
        request.Headers.Add("Origin", origin);

        var response = await client.SendAsync(request, Ct);

        Assert.Equal(allowed, response.Headers.Contains("Access-Control-Allow-Origin"));
    }

    [Fact]
    public async Task Startup_fails_closed_without_a_connection_string()
    {
        await using var factory = new ApiFactory(connectionString: null);

        var ex = Assert.ThrowsAny<Exception>(() => factory.CreateClient());

        Assert.Contains("ConnectionStrings__Default", ex.ToString(), StringComparison.Ordinal);
    }

    private static async Task<T> PostAsync<T>(HttpClient client, string url, object body)
    {
        var response = await client.PostAsJsonAsync(url, body, Ct);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var value = await response.Content.ReadFromJsonAsync<T>(Ct);
        return value ?? throw new InvalidOperationException("Empty response body");
    }
}
