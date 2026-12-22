using SiteDiary.Services.DTOs.Reports;

namespace SiteDiary.Services.Interfaces;

public interface IReportService
{
    Task<ReportSummaryDto?> GetSummaryAsync(int projectId, string userId, CancellationToken ct = default);

    Task<ReportExportResultDto?> ExportAsync(
        int projectId,
        string userId,
        DateOnly? from,
        DateOnly? to,
        string format,
        CancellationToken ct = default);

    Task<IssuesBreakdownDto?> GetIssuesBreakdownAsync(int projectId, string userId, CancellationToken ct = default);
}
