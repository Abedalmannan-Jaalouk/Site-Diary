using Microsoft.EntityFrameworkCore;
using SiteDiary.Data;
using SiteDiary.Data.Entities;
using SiteDiary.Services.DTOs;
using SiteDiary.Services.Exceptions;
using SiteDiary.Services.Interfaces;

namespace SiteDiary.Services.Implementations;

public class SiteDiaryService(AppDbContext db) : ISiteDiaryService
{
    public async Task<IReadOnlyList<ProjectDto>> GetUserProjectsAsync(string userId, CancellationToken ct = default)
    {
        return await db.ProjectMembers
            .AsNoTracking()
            .Where(pm => pm.UserId == userId && pm.Project.IsActive)
            .OrderBy(pm => pm.Project.Name)
            .Select(pm => new ProjectDto(
                pm.Project.Id,
                pm.Project.Name,
                pm.Project.Description,
                pm.Project.IsActive,
                pm.Project.CreatedAt))
            .ToListAsync(ct);
    }

    public async Task<ProjectDto> GetProjectByIdAsync(int projectId, string userId, CancellationToken ct = default)
    {
        var project = await EnsureProjectAccessAsync(projectId, userId, requireActive: false, ct);
        return new ProjectDto(project.Id, project.Name, project.Description, project.IsActive, project.CreatedAt);
    }

    public async Task<ProjectDto> CreateProjectAsync(CreateProjectRequest request, string userId, bool isProjectManager, CancellationToken ct = default)
    {
        if (!isProjectManager)
            throw new ForbiddenException("Only Project Managers can create projects.");

        var normalizedName = request.Name.Trim();
        if (await db.Projects.AnyAsync(p => p.Name == normalizedName, ct))
            throw new ConflictException($"A project named '{normalizedName}' already exists.");

        var project = new Project
        {
            Name = normalizedName,
            Description = request.Description?.Trim(),
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        db.Projects.Add(project);
        await db.SaveChangesAsync(ct);

        db.ProjectMembers.Add(new ProjectMember
        {
            ProjectId = project.Id,
            UserId = userId
        });
        await db.SaveChangesAsync(ct);

        return new ProjectDto(project.Id, project.Name, project.Description, project.IsActive, project.CreatedAt);
    }

    public async Task<IReadOnlyList<DailyReportDto>> GetProjectReportsAsync(int projectId, string userId, CancellationToken ct = default)
    {
        await EnsureProjectAccessAsync(projectId, userId, requireActive: false, ct);

        return await db.DailyReports
            .AsNoTracking()
            .Where(r => r.ProjectId == projectId)
            .OrderByDescending(r => r.ReportDate)
            .Select(r => new DailyReportDto(
                r.Id,
                r.ProjectId,
                r.ReportDate,
                r.CompletedActivities,
                r.WorkerCount,
                r.SiteNotes,
                r.CreatedByUserId,
                r.CreatedByUser.FullName,
                r.CreatedAt))
            .ToListAsync(ct);
    }

    public async Task<DailyReportDto> CreateDailyReportAsync(int projectId, CreateDailyReportRequest request, string userId, CancellationToken ct = default)
    {
        await EnsureProjectAccessAsync(projectId, userId, requireActive: true, ct);

        var duplicateExists = await db.DailyReports
            .AnyAsync(r => r.ProjectId == projectId && r.ReportDate == request.ReportDate, ct);

        if (duplicateExists)
            throw new ConflictException($"A daily report already exists for project {projectId} on {request.ReportDate:yyyy-MM-dd}.");

        var report = new DailyReport
        {
            ProjectId = projectId,
            ReportDate = request.ReportDate,
            CompletedActivities = request.CompletedActivities.Trim(),
            WorkerCount = request.WorkerCount,
            SiteNotes = request.SiteNotes?.Trim(),
            CreatedByUserId = userId,
            CreatedAt = DateTime.UtcNow
        };

        db.DailyReports.Add(report);
        await db.SaveChangesAsync(ct);

        var authorName = await db.Users
            .Where(u => u.Id == userId)
            .Select(u => u.FullName)
            .FirstAsync(ct);

        return new DailyReportDto(
            report.Id,
            report.ProjectId,
            report.ReportDate,
            report.CompletedActivities,
            report.WorkerCount,
            report.SiteNotes,
            report.CreatedByUserId,
            authorName,
            report.CreatedAt);
    }

    public async Task<IReadOnlyList<IssueDto>> GetProjectIssuesAsync(int projectId, IssueStatus? status, string userId, CancellationToken ct = default)
    {
        await EnsureProjectAccessAsync(projectId, userId, requireActive: false, ct);

        var query = db.Issues
            .AsNoTracking()
            .Include(i => i.CreatedByUser)
            .Where(i => i.ProjectId == projectId);

        if (status.HasValue)
            query = query.Where(i => i.Status == status.Value);

        var issues = await query
            .OrderByDescending(i => i.CreatedAt)
            .ToListAsync(ct);

        return issues.Select(MapIssue).ToList();
    }

    public async Task<IssueDto> CreateIssueAsync(int projectId, CreateIssueRequest request, string userId, CancellationToken ct = default)
    {
        await EnsureProjectAccessAsync(projectId, userId, requireActive: true, ct);

        if (request.ReportId.HasValue)
        {
            var reportMatchesProject = await db.DailyReports
                .AnyAsync(r => r.Id == request.ReportId.Value && r.ProjectId == projectId, ct);

            if (!reportMatchesProject)
                throw new BusinessRuleException("The specified daily report does not belong to this project.");
        }
        
        var issue = new Issue
{
    ProjectId = projectId,
    ReportId = request.ReportId,
    Title = request.Title.Trim(),
    Description = request.Description.Trim(),
    Status = IssueStatus.Open,
    CreatedByUserId = userId,
    CreatedAt = DateTime.UtcNow,
    RowVersion = Guid.NewGuid().ToByteArray()
};

         
        db.Issues.Add(issue);
        await db.SaveChangesAsync(ct);

        await db.Entry(issue).Reference(i => i.CreatedByUser).LoadAsync(ct);
        return MapIssue(issue);
    }

    public async Task<IssueDto> UpdateIssueStatusAsync(int projectId, int issueId, UpdateIssueStatusRequest request, string userId, CancellationToken ct = default)
    {
        await EnsureProjectAccessAsync(projectId, userId, requireActive: true, ct);

        var issue = await db.Issues
            .Include(i => i.CreatedByUser)
            .FirstOrDefaultAsync(i => i.Id == issueId && i.ProjectId == projectId, ct)
            ?? throw new NotFoundException($"Issue {issueId} was not found in project {projectId}.");

        byte[] clientRowVersion;
        try
        {
            clientRowVersion = Convert.FromBase64String(request.RowVersion);
        }
        catch (FormatException)
        {
            throw new BusinessRuleException("Invalid RowVersion token format.");
        }

        if (!issue.RowVersion.SequenceEqual(clientRowVersion))
            throw new ConflictException("The issue was modified by another user. Reload and retry.");

        db.Entry(issue).Property(i => i.RowVersion).OriginalValue = clientRowVersion;

        issue.Status = request.Status;
        issue.UpdatedByUserId = userId;
        issue.UpdatedAt = DateTime.UtcNow;

        try
        {
	if (!db.Database.IsSqlServer())
        {
           issue.RowVersion = Guid.NewGuid().ToByteArray();
        }

            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException("The issue was modified by another user. Reload and retry.");
        }

        return MapIssue(issue);
    }

    private async Task<Project> EnsureProjectAccessAsync(int projectId, string userId, bool requireActive, CancellationToken ct)
    {
        var project = await db.Projects
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == projectId, ct)
            ?? throw new NotFoundException($"Project {projectId} was not found.");

        var isMember = await db.ProjectMembers
            .AnyAsync(pm => pm.ProjectId == projectId && pm.UserId == userId, ct);

        if (!isMember)
            throw new ForbiddenException("You do not have access to this project.");

        if (requireActive && !project.IsActive)
            throw new BusinessRuleException("Modifications are not allowed on an inactive project.");

        return project;
    }

    private static IssueDto MapIssue(Issue issue) => new(
        issue.Id,
        issue.ProjectId,
        issue.ReportId,
        issue.Title,
        issue.Description,
        issue.Status,
        issue.CreatedByUserId,
        issue.CreatedByUser.FullName,
        issue.CreatedAt,
        issue.UpdatedByUserId,
        issue.UpdatedAt,
        Convert.ToBase64String(issue.RowVersion));
}
