using System.Net;
using System.Net.Http.Json;
using EmployeeManagement.Models.DTO;

namespace EmployeeManagement.Tests;

public sealed class AssignmentsApiTests(ApiFixture api) : ApiTestBase(api), IClassFixture<ApiFixture>
{
    [Fact]
    public async Task Assign_returns_204_and_shows_in_the_members_and_in_each_employees_projects()
    {
        var project = await CreateProject("Atlas");
        var grace = await CreateEmployee("Grace Example");
        var ada = await CreateEmployee("Ada Example");
        await CreateEmployee("Not Assigned");

        var response = await Assign(project.Id, grace.Id, ada.Id);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var members = await List<EmployeeDto>($"/api/employees?projectId={project.Id}");
        Assert.Equal(["Ada Example", "Grace Example"], members.Items.Select(e => e.Name));
        Assert.Equal(project.Id, Assert.Single((await GetEmployee(grace.Id)).Projects).Id);
    }

    [Fact]
    public async Task Assign_is_idempotent_and_ignores_duplicate_ids()
    {
        var project = await CreateProject("Atlas");
        var grace = await CreateEmployee("Grace Example");

        Assert.Equal(HttpStatusCode.NoContent, (await Assign(project.Id, grace.Id, grace.Id)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await Assign(project.Id, grace.Id)).StatusCode);

        Assert.Single((await GetEmployee(grace.Id)).Projects);
    }

    [Fact]
    public async Task Assign_with_an_unknown_employee_returns_404_naming_the_ids_and_changes_nothing()
    {
        var project = await CreateProject("Atlas");
        var grace = await CreateEmployee("Grace Example");

        var response = await Assign(project.Id, grace.Id, 998, 999);

        await AssertProblem(response, HttpStatusCode.NotFound);
        var body = await response.Content.ReadAsStringAsync(Ct);
        Assert.Contains("998", body, StringComparison.Ordinal);
        Assert.Contains("999", body, StringComparison.Ordinal);
        Assert.Empty((await GetEmployee(grace.Id)).Projects);
    }

    [Fact]
    public async Task Assign_to_an_unknown_project_returns_404_and_changes_nothing()
    {
        var grace = await CreateEmployee("Grace Example");

        await AssertProblem(await Assign(999, grace.Id), HttpStatusCode.NotFound);

        Assert.Empty((await GetEmployee(grace.Id)).Projects);
    }

    [Fact]
    public async Task Assign_validates_the_body_between_1_and_100_ids()
    {
        var project = await CreateProject("Atlas");
        var tooMany = Enumerable.Range(1, 101).ToArray();

        await AssertProblem(await Assign(project.Id), HttpStatusCode.BadRequest, "EmployeeIds");
        await AssertProblem(await Assign(project.Id, tooMany), HttpStatusCode.BadRequest, "EmployeeIds");
        await AssertProblem(await Client.PostAsJsonAsync($"/api/projects/{project.Id}/assignments", new { }, Ct), HttpStatusCode.BadRequest, "EmployeeIds");
        await AssertProblem(await Client.PostAsJsonAsync($"/api/projects/{project.Id}/assignments", new { employeeIds = new[] { "x" } }, Ct), HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Assign_accepts_exactly_100_employees()
    {
        var project = await CreateProject("Atlas");
        var created = await Task.WhenAll(Enumerable.Range(0, 100).Select(i => CreateEmployee($"Employee {i}")));
        var ids = created.Select(e => e.Id).ToArray();

        Assert.Equal(HttpStatusCode.NoContent, (await Assign(project.Id, ids)).StatusCode);

        Assert.Equal(100, (await List<EmployeeDto>($"/api/employees?projectId={project.Id}&pageSize=100")).TotalCount);
    }

    [Fact]
    public async Task Unassign_returns_204_and_removes_only_that_assignment()
    {
        var project = await CreateProject("Atlas");
        var grace = await CreateEmployee("Grace Example");
        var ada = await CreateEmployee("Ada Example");
        await Assign(project.Id, grace.Id, ada.Id);

        var response = await Client.DeleteAsync($"/api/projects/{project.Id}/assignments/{grace.Id}", Ct);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Empty((await GetEmployee(grace.Id)).Projects);
        Assert.Equal(ada.Id, Assert.Single((await List<EmployeeDto>($"/api/employees?projectId={project.Id}")).Items).Id);
        Assert.Equal(HttpStatusCode.OK, (await Client.GetAsync($"/api/employees/{grace.Id}", Ct)).StatusCode);
    }

    [Fact]
    public async Task Unassign_is_idempotent_for_a_known_employee_that_is_not_assigned()
    {
        var project = await CreateProject("Atlas");
        var grace = await CreateEmployee("Grace Example");

        var response = await Client.DeleteAsync($"/api/projects/{project.Id}/assignments/{grace.Id}", Ct);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task Unassign_returns_404_for_an_unknown_project_or_employee()
    {
        var project = await CreateProject("Atlas");
        var grace = await CreateEmployee("Grace Example");

        await AssertProblem(await Client.DeleteAsync($"/api/projects/999/assignments/{grace.Id}", Ct), HttpStatusCode.NotFound);
        await AssertProblem(await Client.DeleteAsync($"/api/projects/{project.Id}/assignments/999", Ct), HttpStatusCode.NotFound);
    }
}
