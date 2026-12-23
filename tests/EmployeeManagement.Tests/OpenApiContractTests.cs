using System.Net;

namespace EmployeeManagement.Tests;

/// <summary>
/// The committed docs/api/openapi.yaml is the contract front ends and the docs site consume.
/// Fails when the running app's document differs; run with UPDATE_CONTRACT=1 to rewrite the file.
/// </summary>
public sealed class OpenApiContractTests
{
    [Fact]
    public async Task Committed_openapi_yaml_matches_the_running_api()
    {
        await using var factory = new ApiFactory("Server=127.0.0.1,1;Database=Unused;User Id=sa;Password=unused;TrustServerCertificate=True");
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/openapi/v1.yaml", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var actual = Normalize(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));

        var path = Path.Combine(FindRepositoryRoot(), "docs", "api", "openapi.yaml");
        if (Environment.GetEnvironmentVariable("UPDATE_CONTRACT") == "1")
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            await File.WriteAllTextAsync(path, actual, TestContext.Current.CancellationToken);
        }

        Assert.True(File.Exists(path), "docs/api/openapi.yaml is missing; run the tests with UPDATE_CONTRACT=1");
        var expected = Normalize(await File.ReadAllTextAsync(path, TestContext.Current.CancellationToken));
        Assert.Equal(expected, actual);
    }

    [Fact]
    public async Task Contract_documents_every_endpoint_and_ProblemDetails_errors()
    {
        await using var factory = new ApiFactory("Server=127.0.0.1,1;Database=Unused;User Id=sa;Password=unused;TrustServerCertificate=True");
        using var client = factory.CreateClient();

        var yaml = await client.GetStringAsync("/openapi/v1.yaml", TestContext.Current.CancellationToken);

        foreach (var expected in new[] { "/api/employees:", "/api/employees/{id}':", "/api/projects:", "/api/projects/{id}':", "/api/projects/{id}/assignments':", "/api/projects/{id}/assignments/{employeeId}':", "name: pageSize", "name: projectId", "ProblemDetails", "ValidationProblemDetails", "'404':", "'400':", "'409':", "'201':", "'204':", "version: 2.0.0" })
        {
            Assert.Contains(expected, yaml, StringComparison.Ordinal);
        }
    }

    private static string Normalize(string text) => text.Replace("\r\n", "\n", StringComparison.Ordinal).TrimEnd() + "\n";

    private static string FindRepositoryRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "global.json")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new InvalidOperationException("Repository root (global.json) not found");
    }
}
