using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Data.SqlClient;
using EmployeeManagement.Models.DTO;

namespace EmployeeManagement.Tests;

/// <summary>
/// One migrated database and API instance per test class (creating a database is slow);
/// the tables are emptied before every test.
/// </summary>
public sealed class ApiFixture(SqlServerFixture sql) : IAsyncLifetime
{
    private ApiFactory? _factory;
    private string _connection = string.Empty;

    public HttpClient Client { get; private set; } = null!;

    public ValueTask InitializeAsync()
    {
        _connection = sql.NewDatabaseConnectionString();
        _factory = new ApiFactory(_connection, migrate: true);
        Client = _factory.CreateClient();
        return ValueTask.CompletedTask;
    }

    public async Task ResetAsync()
    {
        await using var connection = new SqlConnection(_connection);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText =
            "DELETE FROM EmployeeProject; DELETE FROM Employee; DELETE FROM Project;";
        await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        Client?.Dispose();
        if (_factory is not null)
        {
            await _factory.DisposeAsync();
        }
    }
}

[Collection("sql")]
public abstract class ApiTestBase(ApiFixture api) : IAsyncLifetime
{
    protected static readonly CancellationToken Ct = TestContext.Current.CancellationToken;

    protected HttpClient Client => api.Client;

    public async ValueTask InitializeAsync() => await api.ResetAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    protected async Task<EmployeeDto> CreateEmployee(
        string name,
        string? email = null,
        string department = "Engineering",
        string position = "Engineer")
    {
        var response = await Client.PostAsJsonAsync(
            "/api/employees",
            new { name, email = email ?? $"{name.ToLowerInvariant().Replace(' ', '.')}@example.test", position, department, phone = "555-0100" },
            Ct);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<EmployeeDto>(Ct))!;
    }

    protected async Task<ProjectDto> CreateProject(string name, string status = "Active", string manager = "Ada Example")
    {
        var response = await Client.PostAsJsonAsync(
            "/api/projects",
            new { projectName = name, projectVersion = 1, projectDescription = "Invented", projectStatus = status, projectManager = manager },
            Ct);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<ProjectDto>(Ct))!;
    }

    protected async Task<HttpResponseMessage> Assign(int projectId, params int[] employeeIds) =>
        await Client.PostAsJsonAsync($"/api/projects/{projectId}/assignments", new { employeeIds }, Ct);

    protected async Task<PagedResult<T>> List<T>(string url)
    {
        var response = await Client.GetAsync(url, Ct);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<PagedResult<T>>(Ct))!;
    }

    protected Task<EmployeeDto> GetEmployee(int id) => Client.GetFromJsonAsync<EmployeeDto>($"/api/employees/{id}", Ct)!;

    protected async Task AssertProblem(HttpResponseMessage response, HttpStatusCode status, params string[] errorKeys)
    {
        Assert.Equal(status, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        if (errorKeys.Length == 0)
        {
            return;
        }

        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(Ct));
        var errors = json.RootElement.GetProperty("errors");
        foreach (var key in errorKeys)
        {
            Assert.True(errors.TryGetProperty(key, out _), $"errors map has no '{key}': {errors}");
        }
    }
}
