using System.Net;
using System.Net.Http.Json;
using EmployeeManagement.Models.DTO;

namespace EmployeeManagement.Tests;

public sealed class ProjectsApiTests(ApiFixture api) : ApiTestBase(api), IClassFixture<ApiFixture>
{
    [Fact]
    public async Task Create_returns_201_with_a_lower_case_Location_and_the_project()
    {
        var response = await Client.PostAsJsonAsync(
            "/api/projects",
            new { projectName = "Atlas", projectVersion = 2, projectDescription = "Invented", projectStatus = "Active", projectManager = "Ada Example" },
            Ct);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = (await response.Content.ReadFromJsonAsync<ProjectDto>(Ct))!;
        Assert.Equal($"/api/projects/{created.Id}", response.Headers.Location?.ToString());
        var loaded = (await Client.GetFromJsonAsync<ProjectDto>($"/api/projects/{created.Id}", Ct))!;
        Assert.Equal(("Atlas", 2, "Active"), (loaded.ProjectName, loaded.ProjectVersion, loaded.ProjectStatus));
    }

    [Theory]
    [InlineData("{\"projectStatus\":\"Active\"}", "ProjectName")]
    [InlineData("{\"projectName\":\"Atlas\"}", "ProjectStatus")]
    [InlineData("{\"projectName\":\"Atlas\",\"projectStatus\":\"Active\",\"projectVersion\":\"x\"}", "$.projectVersion")]
    public async Task Create_with_an_invalid_body_returns_400_with_an_errors_map(string json, string field)
    {
        var response = await Client.PostAsync("/api/projects", new StringContent(json, System.Text.Encoding.UTF8, "application/json"), Ct);

        await AssertProblem(response, HttpStatusCode.BadRequest, field);
    }

    [Fact]
    public async Task Get_unknown_project_returns_404_problem_details()
    {
        await AssertProblem(await Client.GetAsync("/api/projects/999", Ct), HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Put_replaces_every_field_and_keeps_the_members()
    {
        var project = await CreateProject("Atlas");
        var employee = await CreateEmployee("Grace Example");
        await Assign(project.Id, employee.Id);

        var response = await Client.PutAsJsonAsync(
            $"/api/projects/{project.Id}",
            new { projectName = "Atlas 2", projectVersion = 3, projectDescription = "Changed", projectStatus = "On hold", projectManager = "Bo Example" },
            Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var loaded = (await Client.GetFromJsonAsync<ProjectDto>($"/api/projects/{project.Id}", Ct))!;
        Assert.Equal(("Atlas 2", 3, "Changed", "On hold", "Bo Example"), (loaded.ProjectName, loaded.ProjectVersion, loaded.ProjectDescription, loaded.ProjectStatus, loaded.ProjectManager));
        Assert.Single((await List<EmployeeDto>($"/api/employees?projectId={project.Id}")).Items);
    }

    [Fact]
    public async Task Put_returns_404_for_an_unknown_project_and_400_for_an_invalid_body()
    {
        var project = await CreateProject("Atlas");

        var unknown = await Client.PutAsJsonAsync("/api/projects/999", new { projectName = "X", projectStatus = "Active" }, Ct);
        var invalid = await Client.PutAsJsonAsync($"/api/projects/{project.Id}", new { projectName = "", projectStatus = "" }, Ct);

        await AssertProblem(unknown, HttpStatusCode.NotFound);
        await AssertProblem(invalid, HttpStatusCode.BadRequest, "ProjectName", "ProjectStatus");
    }

    [Fact]
    public async Task Delete_returns_204_removes_the_project_and_its_assignments_but_keeps_the_employees()
    {
        var project = await CreateProject("Atlas");
        var other = await CreateProject("Borealis");
        var employee = await CreateEmployee("Grace Example");
        await Assign(project.Id, employee.Id);
        await Assign(other.Id, employee.Id);

        var response = await Client.DeleteAsync($"/api/projects/{project.Id}", Ct);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        await AssertProblem(await Client.GetAsync($"/api/projects/{project.Id}", Ct), HttpStatusCode.NotFound);
        Assert.Equal(other.Id, Assert.Single((await GetEmployee(employee.Id)).Projects).Id);
    }

    [Fact]
    public async Task Delete_unknown_project_returns_404()
    {
        await AssertProblem(await Client.DeleteAsync("/api/projects/999", Ct), HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task List_returns_the_envelope_sorted_by_project_name_by_default()
    {
        await CreateProject("Cinder");
        await CreateProject("Atlas");
        await CreateProject("Borealis");

        var page = await List<ProjectDto>("/api/projects");

        Assert.Equal((1, 20, 3), (page.Page, page.PageSize, page.TotalCount));
        Assert.Equal(["Atlas", "Borealis", "Cinder"], page.Items.Select(p => p.ProjectName));
    }

    [Fact]
    public async Task List_filters_by_status_searches_and_pages()
    {
        await CreateProject("Atlas", "Active", "Ada Example");
        await CreateProject("Atlantis", "Active", "Bo Example");
        await CreateProject("Borealis", "Planning", "Atwood Example");
        await CreateProject("Cinder", "Active", "Cy Example");

        var active = await List<ProjectDto>("/api/projects?status=Active");
        var search = await List<ProjectDto>("/api/projects?q=AT&sort=-projectName");
        var paged = await List<ProjectDto>("/api/projects?status=Active&sort=projectManager&page=2&pageSize=2");

        Assert.Equal(3, active.TotalCount);
        Assert.Equal(["Borealis", "Atlas", "Atlantis"], search.Items.Select(p => p.ProjectName));
        Assert.Equal((2, 2, 3), (paged.Page, paged.PageSize, paged.TotalCount));
        Assert.Equal(["Cinder"], paged.Items.Select(p => p.ProjectName));
    }

    [Theory]
    [InlineData("page=0")]
    [InlineData("pageSize=101")]
    [InlineData("sort=employees")]
    public async Task List_rejects_bad_paging_and_unknown_sort_fields_with_400(string query)
    {
        await AssertProblem(await Client.GetAsync($"/api/projects?{query}", Ct), HttpStatusCode.BadRequest);
    }
}
