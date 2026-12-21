using System.ComponentModel.DataAnnotations;
using SiteDiary.Data.Entities;

namespace SiteDiary.Services.DTOs;

public record ProjectDto(int Id, string Name, string? Description, bool IsActive, DateTime CreatedAt);

public record CreateProjectRequest(
    [Required, MaxLength(150)] string Name,
    [MaxLength(500)] string? Description);

public record DailyReportDto(
    int Id,
    int ProjectId,
    DateOnly ReportDate,
    string CompletedActivities,
    int WorkerCount,
    string? SiteNotes,
    string CreatedByUserId,
    string CreatedByName,
    DateTime CreatedAt);

public record CreateDailyReportRequest(
    [Required] DateOnly ReportDate,
    [Required, MaxLength(2000)] string CompletedActivities,
    [Range(0, 10000)] int WorkerCount,
    [MaxLength(2000)] string? SiteNotes);

public record IssueDto(
    int Id,
    int ProjectId,
    int? ReportId,
    string Title,
    string Description,
    IssueStatus Status,
    string CreatedByUserId,
    string CreatedByName,
    DateTime CreatedAt,
    string? UpdatedByUserId,
    DateTime? UpdatedAt,
    string RowVersion);

public record CreateIssueRequest(
    int? ReportId,
    [Required, MaxLength(150)] string Title,
    [Required, MaxLength(2000)] string Description);

public record UpdateIssueStatusRequest(
    [Required] IssueStatus Status,
    [Required] string RowVersion);
