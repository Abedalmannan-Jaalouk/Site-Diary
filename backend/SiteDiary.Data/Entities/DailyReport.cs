using System.ComponentModel.DataAnnotations;

namespace SiteDiary.Data.Entities;

public class DailyReport
{
    public int Id { get; set; }

    public int ProjectId { get; set; }
    public Project Project { get; set; } = null!;

    public DateOnly ReportDate { get; set; }

    [Required]
    [MaxLength(2000)]
    public string CompletedActivities { get; set; } = string.Empty;

    [Range(0, 10000)]
    public int WorkerCount { get; set; }

    [MaxLength(2000)]
    public string? SiteNotes { get; set; }

    [Required]
    public string CreatedByUserId { get; set; } = string.Empty;
    public ApplicationUser CreatedByUser { get; set; } = null!;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Issue> Issues { get; set; } = [];
}