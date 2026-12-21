using SiteDiary.Data.Entities;
using SiteDiary.Services.DTOs;

namespace SiteDiary.Services.Interfaces;

public interface ISiteDiaryService
{
    Task<IReadOnlyList<ProjectDto>> GetUserProjectsAsync(string userId, CancellationToken ct = default);
    Task<ProjectDto> GetProjectByIdAsync(int projectId, string userId, CancellationToken ct = default);
    Task<ProjectDto> CreateProjectAsync(CreateProjectRequest request, string userId, bool isProjectManager, CancellationToken ct = default);

    Task<IReadOnlyList<DailyReportDto>> GetProjectReportsAsync(int projectId, string userId, CancellationToken ct = default);
    Task<DailyReportDto> CreateDailyReportAsync(int projectId, CreateDailyReportRequest request, string userId, CancellationToken ct = default);

    Task<IReadOnlyList<IssueDto>> GetProjectIssuesAsync(int projectId, IssueStatus? status, string userId, CancellationToken ct = default);
    Task<IssueDto> CreateIssueAsync(int projectId, CreateIssueRequest request, string userId, CancellationToken ct = default);
    Task<IssueDto> UpdateIssueStatusAsync(int projectId, int issueId, UpdateIssueStatusRequest request, string userId, CancellationToken ct = default);
}
