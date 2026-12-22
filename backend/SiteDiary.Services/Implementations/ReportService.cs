using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SiteDiary.Data;
using SiteDiary.Data.Entities;
using SiteDiary.Services.DTOs.Reports;
using SiteDiary.Services.Interfaces;

namespace SiteDiary.Services.Implementations;

public sealed class ReportService(AppDbContext db) : IReportService
{
    public async Task<ReportSummaryDto?> GetSummaryAsync(
        int projectId,
        string userId,
        CancellationToken ct = default)
    {
        var access = await CheckProjectAccessAsync(projectId, userId, ct);
        if (access == ProjectAccessResult.NotFound)
            return null;


        if (access == ProjectAccessResult.Forbidden)
            throw new UnauthorizedAccessException("User is not a member of this project.");

        var projectName = await db.Projects
            .Where(p => p.Id == projectId)
            .Select(p => p.Name)
            .FirstAsync(ct);

        var reportsStats = await db.DailyReports
            .Where(r => r.ProjectId == projectId)
            .GroupBy(_ => 1)
            .Select(g => new
            {
                Count = g.Count(),
                TotalWorkers = g.Sum(r => r.WorkerCount)
            })
            .FirstOrDefaultAsync(ct);

        var issueCounts = await db.Issues
            .Where(i => i.ProjectId == projectId)
            .GroupBy(i => i.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync(ct);

        var openCount = issueCounts.FirstOrDefault(x => x.Status == IssueStatus.Open)?.Count ?? 0;
        var inProgressCount = issueCounts.FirstOrDefault(x => x.Status == IssueStatus.InProgress)?.Count ?? 0;
        var resolvedCount = issueCounts.FirstOrDefault(x => x.Status == IssueStatus.Resolved)?.Count ?? 0;
        var totalIssues = openCount + inProgressCount + resolvedCount;

        var totalPhotos = await db.IssuePhotos
            .CountAsync(ph => ph.Issue != null && ph.Issue.ProjectId == projectId, ct);

        var totalReports = reportsStats?.Count ?? 0;
        var totalWorkers = reportsStats?.TotalWorkers ?? 0;
        var avgWorkers = totalReports == 0 ? 0.0 : Math.Round((double)totalWorkers / totalReports, 2);

        return new ReportSummaryDto(
            ProjectId: projectId,
            ProjectName: projectName,
            TotalReports: totalReports,
            TotalWorkers: totalWorkers,
            AverageWorkersPerReport: avgWorkers,
            TotalIssues: totalIssues,
            OpenIssues: openCount,
            InProgressIssues: inProgressCount,
            ResolvedIssues: resolvedCount,
            TotalPhotos: totalPhotos
        );
    }

    public async Task<ReportExportResultDto?> ExportAsync(
        int projectId,
        string userId,
        DateOnly? from,
        DateOnly? to,
        string format,
        CancellationToken ct = default)
    {
        if (from.HasValue && to.HasValue && from.Value > to.Value)
            throw new ArgumentException("'from' date cannot be greater than 'to' date.");

        var access = await CheckProjectAccessAsync(projectId, userId, ct);
        if (access == ProjectAccessResult.NotFound)
            return null;


        if (access == ProjectAccessResult.Forbidden)
            throw new UnauthorizedAccessException("User is not a member of this project.");

        var query = db.DailyReports
            .AsNoTracking()
            .Where(r => r.ProjectId == projectId);

        if (from.HasValue)
            query = query.Where(r => r.ReportDate >= from.Value);

        if (to.HasValue)
            query = query.Where(r => r.ReportDate <= to.Value);

        var reports = await query
            .OrderBy(r => r.ReportDate)
            .Select(r => new
            {
                r.Id,
                r.ReportDate,
                r.WorkerCount,
                r.CompletedActivities,
                r.SiteNotes,
                r.CreatedByUserId
            })
            .ToListAsync(ct);

        var normalizedFormat = string.IsNullOrWhiteSpace(format) ? "csv" : format.Trim().ToLowerInvariant();
        if (normalizedFormat == "json")
        {
            var json = JsonSerializer.Serialize(reports, new JsonSerializerOptions { WriteIndented = true });
            return new ReportExportResultDto(json, "application/json", $"project-{projectId}-reports.json");
        }

        if (normalizedFormat != "csv")
            throw new ArgumentException("Unsupported export format. Use 'csv' or 'json'.");

        var sb = new StringBuilder();
        sb.AppendLine("Id,ReportDate,WorkerCount,CompletedActivities,SiteNotes,CreatedByUserId");

        foreach (var r in reports)
        {
            sb.Append(r.Id).Append(',');
            sb.Append(EscapeCsv(r.ReportDate.ToString("yyyy-MM-dd"))).Append(',');
            sb.Append(r.WorkerCount).Append(',');
            sb.Append(EscapeCsv(r.CompletedActivities)).Append(',');
            sb.Append(EscapeCsv(r.SiteNotes ?? string.Empty)).Append(',');
            sb.Append(EscapeCsv(r.CreatedByUserId));
            sb.AppendLine();
        }

        return new ReportExportResultDto(sb.ToString(), "text/csv", $"project-{projectId}-reports.csv");
    }

    public async Task<IssuesBreakdownDto?> GetIssuesBreakdownAsync(
        int projectId,
        string userId,
        CancellationToken ct = default)
    {
        var access = await CheckProjectAccessAsync(projectId, userId, ct);
        if (access == ProjectAccessResult.NotFound)
            return null;


        if (access == ProjectAccessResult.Forbidden)
            throw new UnauthorizedAccessException("User is not a member of this project.");

        var rows = await db.Issues
            .AsNoTracking()
            .Where(i => i.ProjectId == projectId)
            .Select(i => new
            {
                i.ReportId,
                ReportDate = i.Report != null ? (DateOnly?)i.Report.ReportDate : null,
                i.Status
            })
            .ToListAsync(ct);

        var items = rows
            .GroupBy(x => new { x.ReportId, x.ReportDate })
            .Select(g =>
            {
                var open = g.Count(x => x.Status == IssueStatus.Open);
                var inProgress = g.Count(x => x.Status == IssueStatus.InProgress);
                var resolved = g.Count(x => x.Status == IssueStatus.Resolved);

                return new IssueBreakdownItemDto(
                    ReportId: g.Key.ReportId,
                    ReportDate: g.Key.ReportDate,
                    OpenCount: open,
                    InProgressCount: inProgress,
                    ResolvedCount: resolved,
                    TotalCount: open + inProgress + resolved
                );
            })
            .OrderBy(x => x.ReportDate)
            .ThenBy(x => x.ReportId)
            .ToList();

        return new IssuesBreakdownDto(projectId, items);
    }

    private async Task<ProjectAccessResult> CheckProjectAccessAsync(
        int projectId,
        string userId,
        CancellationToken ct)
    {
        var exists = await db.Projects.AnyAsync(p => p.Id == projectId, ct);
        if (!exists)
            return ProjectAccessResult.NotFound;

        var isMember = await db.ProjectMembers
            .AnyAsync(pm => pm.ProjectId == projectId && pm.UserId == userId, ct);

        return isMember ? ProjectAccessResult.Allowed : ProjectAccessResult.Forbidden;
    }

    private static string EscapeCsv(string value)
    {
        if (!value.Contains(',') && !value.Contains('"') && !value.Contains('\n') && !value.Contains('\r'))
            return value;

        return $"\"{value.Replace("\"", "\"\"")}\"";
    }

    private enum ProjectAccessResult
    {
        NotFound,
        Forbidden,
        Allowed
    }
}
