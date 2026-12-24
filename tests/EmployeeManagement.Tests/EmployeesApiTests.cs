using System.Net;
using System.Net.Http.Json;
using EmployeeManagement.Models.DTO;

namespace EmployeeManagement.Tests;

public sealed class EmployeesApiTests(ApiFixture api) : ApiTestBase(api), IClassFixture<ApiFixture>
{
    [Fact]
    public async Task Create_returns_201_with_a_lower_case_Location_and_the_employee()
    {
        var response = await Client.PostAsJsonAsync(
            "/api/employees",
            new { name = "Grace Example", email = "grace@example.test", position = "Engineer", department = "Engineering", phone = "555-0100" },
            Ct);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = (await response.Content.ReadFromJsonAsync<EmployeeDto>(Ct))!;
        Assert.True(created.Id > 0);
        Assert.Equal($"/api/employees/{created.Id}", response.Headers.Location?.ToString());
        var loaded = await GetEmployee(created.Id);
        Assert.Equal("Grace Example", loaded.Name);
        Assert.Equal("grace@example.test", loaded.Email);
        Assert.Empty(loaded.Projects);
    }

    [Fact]
    public async Task Create_ignores_unknown_properties_such_as_an_id()
    {
        var response = await Client.PostAsJsonAsync("/api/employees", new { id = 99, name = "Grace Example", email = "grace@example.test" }, Ct);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = (await response.Content.ReadFromJsonAsync<EmployeeDto>(Ct))!;
        Assert.NotEqual(99, created.Id);
    }

    [Theory]
    [InlineData("{\"email\":\"a@example.test\"}", "Name")]
    [InlineData("{\"name\":\"\",\"email\":\"a@example.test\"}", "Name")]
    [InlineData("{\"name\":\"No Email\"}", "Email")]
    [InlineData("{\"name\":\"Bad Email\",\"email\":\"not-an-email\"}", "Email")]
    [InlineData("{\"name\":\"Too Long Phone\",\"email\":\"a@example.test\",\"phone\":\"123456789012345678901234567890123456789012345678901\"}", "Phone")]
    public async Task Create_with_an_invalid_body_returns_400_with_an_errors_map_per_field(string json, string field)
    {
        var response = await Client.PostAsync("/api/employees", new StringContent(json, System.Text.Encoding.UTF8, "application/json"), Ct);

        await AssertProblem(response, HttpStatusCode.BadRequest, field);
        Assert.Empty((await List<EmployeeDto>("/api/employees")).Items);
    }

    [Fact]
    public async Task Create_with_a_duplicate_email_returns_409_ignoring_case()
    {
        await CreateEmployee("Grace Example", "grace@example.test");

        var response = await Client.PostAsJsonAsync("/api/employees", new { name = "Other Grace", email = "GRACE@example.test" }, Ct);

        await AssertProblem(response, HttpStatusCode.Conflict);
        Assert.Single((await List<EmployeeDto>("/api/employees")).Items);
    }

    [Fact]
    public async Task Get_unknown_employee_returns_404_problem_details()
    {
        await AssertProblem(await Client.GetAsync("/api/employees/999", Ct), HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Put_replaces_every_field_and_keeps_the_assignments()
    {
        var employee = await CreateEmployee("Grace Example", "grace@example.test");
        var project = await CreateProject("Atlas");
        Assert.Equal(HttpStatusCode.NoContent, (await Assign(project.Id, employee.Id)).StatusCode);

        var response = await Client.PutAsJsonAsync(
            $"/api/employees/{employee.Id}",
            new { name = "Grace Hopper", email = "grace.hopper@example.test", position = "Admiral", department = "Navy", phone = "555-0199" },
            Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updated = (await response.Content.ReadFromJsonAsync<EmployeeDto>(Ct))!;
        Assert.Equal(employee.Id, updated.Id);
        var loaded = await GetEmployee(employee.Id);
        Assert.Equal(("Grace Hopper", "grace.hopper@example.test", "Admiral", "Navy", "555-0199"), (loaded.Name, loaded.Email, loaded.Position, loaded.Department, loaded.Phone));
        Assert.Equal(project.Id, Assert.Single(loaded.Projects).Id);
    }

    [Fact]
    public async Task Put_keeping_the_own_email_succeeds_but_taking_another_ones_returns_409()
    {
        var grace = await CreateEmployee("Grace Example", "grace@example.test");
        await CreateEmployee("Ada Example", "ada@example.test");

        var same = await Client.PutAsJsonAsync($"/api/employees/{grace.Id}", new { name = "Grace Renamed", email = "grace@example.test" }, Ct);
        var taken = await Client.PutAsJsonAsync($"/api/employees/{grace.Id}", new { name = "Grace Renamed", email = "ada@example.test" }, Ct);

        Assert.Equal(HttpStatusCode.OK, same.StatusCode);
        await AssertProblem(taken, HttpStatusCode.Conflict);
        Assert.Equal("grace@example.test", (await GetEmployee(grace.Id)).Email);
    }

    [Fact]
    public async Task Put_returns_404_for_an_unknown_employee_and_400_for_an_invalid_body()
    {
        var employee = await CreateEmployee("Grace Example");

        var unknown = await Client.PutAsJsonAsync("/api/employees/999", new { name = "X", email = "x@example.test" }, Ct);
        var invalid = await Client.PutAsJsonAsync($"/api/employees/{employee.Id}", new { name = "", email = "bad" }, Ct);

        await AssertProblem(unknown, HttpStatusCode.NotFound);
        await AssertProblem(invalid, HttpStatusCode.BadRequest, "Name", "Email");
        Assert.Equal("Grace Example", (await GetEmployee(employee.Id)).Name);
    }

    [Fact]
    public async Task Delete_returns_204_removes_the_employee_and_their_assignments_only()
    {
        var grace = await CreateEmployee("Grace Example");
        var ada = await CreateEmployee("Ada Example");
        var project = await CreateProject("Atlas");
        await Assign(project.Id, grace.Id, ada.Id);

        var response = await Client.DeleteAsync($"/api/employees/{grace.Id}", Ct);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        await AssertProblem(await Client.GetAsync($"/api/employees/{grace.Id}", Ct), HttpStatusCode.NotFound);
        var members = await List<EmployeeDto>($"/api/employees?projectId={project.Id}");
        Assert.Equal(ada.Id, Assert.Single(members.Items).Id);
        Assert.Equal(HttpStatusCode.OK, (await Client.GetAsync($"/api/projects/{project.Id}", Ct)).StatusCode);
    }

    [Fact]
    public async Task Delete_unknown_employee_returns_404()
    {
        await AssertProblem(await Client.DeleteAsync("/api/employees/999", Ct), HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task The_v1_assignment_route_is_gone()
    {
        var employee = await CreateEmployee("Grace Example");

        var response = await Client.PostAsJsonAsync($"/api/employees/assignEmployeesOnProjects?employeeId={employee.Id}", new[] { 1 }, Ct);

        Assert.True(response.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.MethodNotAllowed, $"expected 404 or 405, got {(int)response.StatusCode}");
    }

    [Fact]
    public async Task List_returns_the_envelope_sorted_by_name_by_default()
    {
        await CreateEmployee("Cleo Example");
        await CreateEmployee("Ada Example");
        await CreateEmployee("Bea Example");

        var page = await List<EmployeeDto>("/api/employees");

        Assert.Equal((1, 20, 3), (page.Page, page.PageSize, page.TotalCount));
        Assert.Equal(["Ada Example", "Bea Example", "Cleo Example"], page.Items.Select(e => e.Name));
    }

    [Fact]
    public async Task List_pages_with_a_total_count()
    {
        foreach (var name in new[] { "E1", "E2", "E3", "E4", "E5" })
        {
            await CreateEmployee(name);
        }

        var second = await List<EmployeeDto>("/api/employees?page=2&pageSize=2");
        var last = await List<EmployeeDto>("/api/employees?page=3&pageSize=2");
        var beyond = await List<EmployeeDto>("/api/employees?page=4&pageSize=2");

        Assert.Equal((2, 2, 5), (second.Page, second.PageSize, second.TotalCount));
        Assert.Equal(["E3", "E4"], second.Items.Select(e => e.Name));
        Assert.Equal(["E5"], last.Items.Select(e => e.Name));
        Assert.Empty(beyond.Items);
        Assert.Equal(5, beyond.TotalCount);
    }

    [Theory]
    [InlineData("page=0")]
    [InlineData("page=-1")]
    [InlineData("pageSize=0")]
    [InlineData("pageSize=101")]
    [InlineData("page=abc")]
    [InlineData("sort=salary")]
    [InlineData("sort=name,-phone")]
    public async Task List_rejects_bad_paging_and_unknown_sort_fields_with_400(string query)
    {
        var response = await Client.GetAsync($"/api/employees?{query}", Ct);

        await AssertProblem(response, HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task List_accepts_the_maximum_page_size()
    {
        Assert.Equal(100, (await List<EmployeeDto>("/api/employees?pageSize=100")).PageSize);
    }

    [Fact]
    public async Task List_sorts_by_several_fields_and_descending_with_a_stable_tie_break()
    {
        await CreateEmployee("Ann", "ann1@example.test", department: "Sales");
        await CreateEmployee("Ann", "ann2@example.test", department: "Engineering");
        await CreateEmployee("Bob", "bob@example.test", department: "Engineering");

        var byNameDesc = await List<EmployeeDto>("/api/employees?sort=-name");
        var byDepartmentThenName = await List<EmployeeDto>("/api/employees?sort=department,-name");

        Assert.Equal(["Bob", "Ann", "Ann"], byNameDesc.Items.Select(e => e.Name));
        Assert.Equal(["ann1@example.test", "ann2@example.test"], byNameDesc.Items.Where(e => e.Name == "Ann").Select(e => e.Email));
        Assert.Equal(["bob@example.test", "ann2@example.test", "ann1@example.test"], byDepartmentThenName.Items.Select(e => e.Email));
    }

    [Fact]
    public async Task List_searches_name_email_and_position_ignoring_case_and_nothing_else()
    {
        await CreateEmployee("Joanna Example", "j@example.test", department: "Engineering", position: "Engineer");
        await CreateEmployee("Bob Example", "bob@example.test", department: "Engineering", position: "Planner");
        await CreateEmployee("Cy Example", "cy@example.test", department: "Annex", position: "Engineer");
        await CreateEmployee("Di Example", "di.ANN@example.test", department: "Sales", position: "Clerk");
        await CreateEmployee("Ed Example", "ed@example.test", department: "Sales", position: "Annotator");

        var page = await List<EmployeeDto>("/api/employees?q=ANN");

        // Matches: Joanna (name), Bob (position Planner), Di (email), Ed (position Annotator). Cy only has the department Annex, which is not searched.
        Assert.Equal(["Bob Example", "Di Example", "Ed Example", "Joanna Example"], page.Items.Select(e => e.Name));
        Assert.Equal(4, page.TotalCount);
    }

    [Fact]
    public async Task List_treats_wildcard_characters_in_q_literally()
    {
        await CreateEmployee("Percent 100%", "p@example.test");
        await CreateEmployee("Plain Name", "q@example.test");

        var page = await List<EmployeeDto>("/api/employees?q=%25");

        Assert.Equal("Percent 100%", Assert.Single(page.Items).Name);
    }

    [Fact]
    public async Task List_combines_q_department_sort_and_paging()
    {
        foreach (var name in new[] { "Ann A", "Ann B", "Ann C", "Ann D", "Bob" })
        {
            await CreateEmployee(name, department: "Engineering");
        }

        await CreateEmployee("Ann Z", department: "Sales");

        var page = await List<EmployeeDto>("/api/employees?q=ann&department=Engineering&sort=-name&page=2&pageSize=3");

        Assert.Equal((2, 3, 4), (page.Page, page.PageSize, page.TotalCount));
        Assert.Equal(["Ann A"], page.Items.Select(e => e.Name));
    }

    [Fact]
    public async Task List_filters_by_project_membership()
    {
        var grace = await CreateEmployee("Grace Example");
        await CreateEmployee("Ada Example");
        var atlas = await CreateProject("Atlas");
        var borealis = await CreateProject("Borealis");
        await Assign(atlas.Id, grace.Id);

        Assert.Equal(grace.Id, Assert.Single((await List<EmployeeDto>($"/api/employees?projectId={atlas.Id}")).Items).Id);
        Assert.Empty((await List<EmployeeDto>($"/api/employees?projectId={borealis.Id}")).Items);
        Assert.Empty((await List<EmployeeDto>("/api/employees?projectId=999")).Items);
    }
}
