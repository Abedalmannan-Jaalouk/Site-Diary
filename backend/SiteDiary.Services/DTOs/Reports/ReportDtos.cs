namespace SiteDiary.Services.DTOs.Reports;

public sealed record ReportSummaryDto(
    int ProjectId,
    string ProjectName,
    int TotalReports,
    int TotalWorkers,
    double AverageWorkersPerReport,
    int TotalIssues,
    int OpenIssues,
    int InProgressIssues,
    int ResolvedIssues,
    int TotalPhotos
);

public sealed record IssueBreakdownItemDto(
    int? ReportId,
    DateOnly? ReportDate,
    int OpenCount,
    int InProgressCount,
    int ResolvedCount,
    int TotalCount
);

public sealed record IssuesBreakdownDto(
    int ProjectId,
    IReadOnlyList<IssueBreakdownItemDto> Items
);

public sealed record ReportExportResultDto(
    string Content,
    string ContentType,
    string FileName
);
