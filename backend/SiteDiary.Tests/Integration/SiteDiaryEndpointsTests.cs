using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using SiteDiary.Api.DTOs.Auth;
using SiteDiary.Data;
using SiteDiary.Data.Entities;
using SiteDiary.Services.DTOs;

namespace SiteDiary.Tests.Integration;

public class SiteDiaryEndpointsTests(CustomWebApplicationFactory factory)
    : IClassFixture<CustomWebApplicationFactory>
{
    private const string Password = "Test@12345!";
    private const string EngineerEmail = "engineer1@example.test";
    private const string ManagerEmail = "manager1@example.test";

    [Fact]
    public async Task T02_Projects_MembershipAndRoleAuthorization_BehavesAsExpected()
    {
        var (managerId, engineerId, activeProjectId, foreignProjectId) = await SeedProjectsAndMembersAsync();

        using var engineerClient = await CreateAuthenticatedClientAsync(EngineerEmail);
        using var managerClient = await CreateAuthenticatedClientAsync(ManagerEmail);

        // Engineer sees only projects they are a member of
        var engineerProjects = await engineerClient.GetFromJsonAsync<List<ProjectDto>>("/api/projects");
        Assert.NotNull(engineerProjects);
        Assert.Contains(engineerProjects, p => p.Id == activeProjectId);
        Assert.DoesNotContain(engineerProjects, p => p.Id == foreignProjectId);

        // Engineer gets 403 on a project they do not belong to
        var forbiddenProjectResponse = await engineerClient.GetAsync($"/api/projects/{foreignProjectId}");
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenProjectResponse.StatusCode);

        // Engineer cannot create a project -> 403
        var engineerCreateResponse = await engineerClient.PostAsJsonAsync("/api/projects",
            new CreateProjectRequest("Blocked Project", "Should fail"));
        Assert.Equal(HttpStatusCode.Forbidden, engineerCreateResponse.StatusCode);

        // ProjectManager can create a project -> 201 and becomes member
        var managerCreateResponse = await managerClient.PostAsJsonAsync("/api/projects",
            new CreateProjectRequest($"Manager Project {Guid.NewGuid():N}", "Created in T-02"));
        Assert.Equal(HttpStatusCode.Created, managerCreateResponse.StatusCode);

        var createdProject = await managerCreateResponse.Content.ReadFromJsonAsync<ProjectDto>();
        Assert.NotNull(createdProject);
        Assert.NotEqual(managerId, engineerId);
    }

    [Fact]
    public async Task T04_DailyReports_DuplicatesAndInactiveProject_BehavesAsExpected()
    {
        var (_, _, activeProjectId, inactiveProjectId) = await SeedProjectsAndMembersAsync(
            includeEngineerInSecondProject: true,
            secondProjectActive: false);

        using var engineerClient = await CreateAuthenticatedClientAsync(EngineerEmail);

        var reportDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-1));
        var request = new CreateDailyReportRequest(reportDate, "Concrete pouring", 12, "Clear weather");

        // First report -> 201
        var firstResponse = await engineerClient.PostAsJsonAsync($"/api/projects/{activeProjectId}/reports", request);
        Assert.Equal(HttpStatusCode.Created, firstResponse.StatusCode);

        // Duplicate report for same project & date -> 409
        var duplicateResponse = await engineerClient.PostAsJsonAsync($"/api/projects/{activeProjectId}/reports", request);
        Assert.Equal(HttpStatusCode.Conflict, duplicateResponse.StatusCode);

        // Report on inactive project -> 400
        var inactiveResponse = await engineerClient.PostAsJsonAsync($"/api/projects/{inactiveProjectId}/reports", request);
        Assert.Equal(HttpStatusCode.BadRequest, inactiveResponse.StatusCode);
    }

    [Fact]
    public async Task T05_Issues_CreateAndOptimisticConcurrency_BehavesAsExpected()
    {
        var (_, _, activeProjectId, _) = await SeedProjectsAndMembersAsync();

        using var engineerClient = await CreateAuthenticatedClientAsync(EngineerEmail);

        // Create issue -> 201 with Open status and RowVersion
        var createResponse = await engineerClient.PostAsJsonAsync($"/api/projects/{activeProjectId}/issues",
            new CreateIssueRequest(null, "Crack in slab", "Hairline crack near column B2"));
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        var created = await createResponse.Content.ReadFromJsonAsync<IssueDto>();
        Assert.NotNull(created);
        Assert.Equal(IssueStatus.Open, created.Status);
        Assert.False(string.IsNullOrWhiteSpace(created.RowVersion));

        // Update with current RowVersion -> 200
        var firstUpdate = await engineerClient.PatchAsJsonAsync(
            $"/api/projects/{activeProjectId}/issues/{created.Id}/status",
            new UpdateIssueStatusRequest(IssueStatus.InProgress, created.RowVersion));
        Assert.Equal(HttpStatusCode.OK, firstUpdate.StatusCode);

        var updated = await firstUpdate.Content.ReadFromJsonAsync<IssueDto>();
        Assert.NotNull(updated);
        Assert.Equal(IssueStatus.InProgress, updated.Status);

        // Update with stale RowVersion -> 409 Conflict
        var staleUpdate = await engineerClient.PatchAsJsonAsync(
            $"/api/projects/{activeProjectId}/issues/{created.Id}/status",
            new UpdateIssueStatusRequest(IssueStatus.Resolved, created.RowVersion));
        Assert.Equal(HttpStatusCode.Conflict, staleUpdate.StatusCode);
    }
    [Fact]
public async Task T06_ReportSummary_NonExistentProject_ReturnsNotFound()
{
    var client = await CreateAuthenticatedClientAsync("engineer1@example.test");

    var response = await client.GetAsync("/api/projects/999999/reports/summary");

    Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
}

[Fact]
public async Task T07_ReportExport_InvalidDateRange_ReturnsBadRequest()
{
    var client = await CreateAuthenticatedClientAsync("engineer1@example.test");
    var (_, _, activeProjectId, _) = await SeedProjectsAndMembersAsync();

    var response = await client.GetAsync(
        $"/api/projects/{activeProjectId}/reports/export?from=2026-12-31&to=2026-12-01&format=csv");

    Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
}

[Fact]
public async Task T08_ReportEndpoints_SummaryExportCsvAndIssuesBreakdown_Succeed()
{
    var client = await CreateAuthenticatedClientAsync("engineer1@example.test");
    var (_, _, activeProjectId, _) = await SeedProjectsAndMembersAsync();

    var summaryResponse = await client.GetAsync($"/api/projects/{activeProjectId}/reports/summary");
    Assert.Equal(HttpStatusCode.OK, summaryResponse.StatusCode);

    var csvResponse = await client.GetAsync(
        $"/api/projects/{activeProjectId}/reports/export?from=2026-01-01&to=2026-12-31&format=csv");
    Assert.Equal(HttpStatusCode.OK, csvResponse.StatusCode);
    Assert.Equal("text/csv", csvResponse.Content.Headers.ContentType?.MediaType);

    var breakdownResponse = await client.GetAsync($"/api/projects/{activeProjectId}/reports/issues-breakdown");
    Assert.Equal(HttpStatusCode.OK, breakdownResponse.StatusCode);
}



    private async Task<HttpClient> CreateAuthenticatedClientAsync(string email)
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true
        });

        var loginResponse = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest
        {
            Email = email,
            Password = Password
        });

        loginResponse.EnsureSuccessStatusCode();
        return client;
    }

    private async Task<(string ManagerId, string EngineerId, int ActiveProjectId, int SecondaryProjectId)>
        SeedProjectsAndMembersAsync(bool includeEngineerInSecondProject = false, bool secondProjectActive = true)
    {
        using var scope = factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var engineer = await userManager.FindByEmailAsync(EngineerEmail)
            ?? throw new InvalidOperationException("Seeded engineer not found.");

        var manager = await userManager.FindByEmailAsync(ManagerEmail);
        if (manager is null)
        {
            manager = new ApplicationUser
            {
                UserName = ManagerEmail,
                Email = ManagerEmail,
                FullName = "Project Manager One",
                EmailConfirmed = true
            };
            var created = await userManager.CreateAsync(manager, Password);
            if (!created.Succeeded)
                throw new InvalidOperationException(string.Join(", ", created.Errors.Select(e => e.Description)));
            await userManager.AddToRoleAsync(manager, "ProjectManager");
        }

        var suffix = Guid.NewGuid().ToString("N")[..8];
        var activeProject = new Project
        {
            Name = $"Active-{suffix}",
            Description = "Active test project",
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        var secondaryProject = new Project
        {
            Name = $"Secondary-{suffix}",
            Description = "Secondary test project",
            IsActive = secondProjectActive,
            CreatedAt = DateTime.UtcNow
        };

        db.Projects.AddRange(activeProject, secondaryProject);
        await db.SaveChangesAsync();

        db.ProjectMembers.Add(new ProjectMember { ProjectId = activeProject.Id, UserId = engineer.Id });
        db.ProjectMembers.Add(new ProjectMember { ProjectId = secondaryProject.Id, UserId = manager.Id });

        if (includeEngineerInSecondProject)
        {
            db.ProjectMembers.Add(new ProjectMember { ProjectId = secondaryProject.Id, UserId = engineer.Id });
        }

        await db.SaveChangesAsync();
        return (manager.Id, engineer.Id, activeProject.Id, secondaryProject.Id);
    }
}
