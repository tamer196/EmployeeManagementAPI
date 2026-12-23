using System.Net;
using System.Net.Http.Json;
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
        var employees = await client.GetFromJsonAsync<PagedResult<EmployeeDto>>("/api/employees?pageSize=100", Ct);
        var projects = await client.GetFromJsonAsync<PagedResult<ProjectDto>>("/api/projects?pageSize=100", Ct);
        Assert.NotNull(employees);
        Assert.NotNull(projects);
        return (employees.TotalCount, projects.TotalCount, employees.Items.Select(e => e.Department).Distinct().Count());
    }

    [Fact]
    public async Task Server_errors_are_problem_details_that_leak_nothing()
    {
        await using var factory = new ApiFactory(UnreachableDatabase);
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/employees", Ct);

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
