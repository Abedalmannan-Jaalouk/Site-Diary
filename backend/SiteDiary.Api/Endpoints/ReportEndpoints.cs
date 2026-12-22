using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using SiteDiary.Services.Interfaces;

namespace SiteDiary.Api.Endpoints;

public static class ReportEndpoints
{
    public static IEndpointRouteBuilder MapReportEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/projects/{projectId:int}/reports")
            .RequireAuthorization();

        group.MapGet("/summary", async (
            int projectId,
            ClaimsPrincipal user,
            IReportService reportService,
            CancellationToken ct) =>
        {
            var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId))
                return Results.Unauthorized();

            try
            {
                var summary = await reportService.GetSummaryAsync(projectId, userId, ct);
                return summary is null ? Results.NotFound() : Results.Ok(summary);
            }
            catch (UnauthorizedAccessException)
            {
                return Results.Forbid();
            }
        });

        group.MapGet("/export", async (
            int projectId,
            [FromQuery] string? from,
            [FromQuery] string? to,
            [FromQuery] string? format,
            ClaimsPrincipal user,
            IReportService reportService,
            CancellationToken ct) =>
        {
            var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId))
                return Results.Unauthorized();

            DateOnly? fromDate = null;
            if (!string.IsNullOrWhiteSpace(from))
            {
                if (!DateOnly.TryParse(from, out var parsedFrom))
                    return Results.BadRequest(new { error = "Invalid 'from' date format. Expected YYYY-MM-DD." });
                fromDate = parsedFrom;
            }

            DateOnly? toDate = null;
            if (!string.IsNullOrWhiteSpace(to))
            {
                if (!DateOnly.TryParse(to, out var parsedTo))
                    return Results.BadRequest(new { error = "Invalid 'to' date format. Expected YYYY-MM-DD." });
                toDate = parsedTo;
            }

            try
            {
                var result = await reportService.ExportAsync(projectId, userId, fromDate, toDate, format ?? "csv", ct);
                if (result is null)
                    return Results.NotFound();

                var bytes = Encoding.UTF8.GetBytes(result.Content);
                return Results.File(bytes, result.ContentType, result.FileName);
            }
            catch (ArgumentException ex)
            {
                return Results.BadRequest(new { error = ex.Message });
            }
            catch (UnauthorizedAccessException)
            {
                return Results.Forbid();
            }
        });

        group.MapGet("/issues-breakdown", async (
            int projectId,
            ClaimsPrincipal user,
            IReportService reportService,
            CancellationToken ct) =>
        {
            var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId))
                return Results.Unauthorized();

            try
            {
                var breakdown = await reportService.GetIssuesBreakdownAsync(projectId, userId, ct);
                return breakdown is null ? Results.NotFound() : Results.Ok(breakdown);
            }
            catch (UnauthorizedAccessException)
            {
                return Results.Forbid();
            }
        });

        return app;
    }
}
