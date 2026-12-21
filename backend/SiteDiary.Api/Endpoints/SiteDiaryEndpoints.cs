using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using SiteDiary.Data.Entities;
using SiteDiary.Services.DTOs;
using SiteDiary.Services.Interfaces;

namespace SiteDiary.Api.Endpoints;

public static class SiteDiaryEndpoints
{
    public static IEndpointRouteBuilder MapSiteDiaryEndpoints(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api")
            .RequireAuthorization();

        api.MapGet("/projects", async (ClaimsPrincipal user, ISiteDiaryService service, CancellationToken ct) =>
        {
            var userId = GetUserId(user);
            var projects = await service.GetUserProjectsAsync(userId, ct);
            return Results.Ok(projects);
        });

        api.MapGet("/projects/{projectId:int}", async (int projectId, ClaimsPrincipal user, ISiteDiaryService service, CancellationToken ct) =>
        {
            var userId = GetUserId(user);
            var project = await service.GetProjectByIdAsync(projectId, userId, ct);
            return Results.Ok(project);
        });

        api.MapPost("/projects", async ([FromBody] CreateProjectRequest request, ClaimsPrincipal user, ISiteDiaryService service, CancellationToken ct) =>
        {
            var userId = GetUserId(user);
            var isManager = user.IsInRole("ProjectManager");
            var created = await service.CreateProjectAsync(request, userId, isManager, ct);
            return Results.Created($"/api/projects/{created.Id}", created);
        });

        api.MapGet("/projects/{projectId:int}/reports", async (int projectId, ClaimsPrincipal user, ISiteDiaryService service, CancellationToken ct) =>
        {
            var userId = GetUserId(user);
            var reports = await service.GetProjectReportsAsync(projectId, userId, ct);
            return Results.Ok(reports);
        });

        api.MapPost("/projects/{projectId:int}/reports", async (int projectId, [FromBody] CreateDailyReportRequest request, ClaimsPrincipal user, ISiteDiaryService service, CancellationToken ct) =>
        {
            var userId = GetUserId(user);
            var created = await service.CreateDailyReportAsync(projectId, request, userId, ct);
            return Results.Created($"/api/projects/{projectId}/reports/{created.Id}", created);
        });

        api.MapGet("/projects/{projectId:int}/issues", async (int projectId, [FromQuery] IssueStatus? status, ClaimsPrincipal user, ISiteDiaryService service, CancellationToken ct) =>
        {
            var userId = GetUserId(user);
            var issues = await service.GetProjectIssuesAsync(projectId, status, userId, ct);
            return Results.Ok(issues);
        });

        api.MapPost("/projects/{projectId:int}/issues", async (int projectId, [FromBody] CreateIssueRequest request, ClaimsPrincipal user, ISiteDiaryService service, CancellationToken ct) =>
        {
            var userId = GetUserId(user);
            var created = await service.CreateIssueAsync(projectId, request, userId, ct);
            return Results.Created($"/api/projects/{projectId}/issues/{created.Id}", created);
        });

        api.MapPatch("/projects/{projectId:int}/issues/{issueId:int}/status", async (int projectId, int issueId, [FromBody] UpdateIssueStatusRequest request, ClaimsPrincipal user, ISiteDiaryService service, CancellationToken ct) =>
        {
            var userId = GetUserId(user);
            var updated = await service.UpdateIssueStatusAsync(projectId, issueId, request, userId, ct);
            return Results.Ok(updated);
        });

        return app;
    }

    private static string GetUserId(ClaimsPrincipal user) =>
        user.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new UnauthorizedAccessException("Missing user identifier claim.");
}
