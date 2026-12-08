using System.ComponentModel.DataAnnotations;

namespace SiteDiary.Data.Entities;

public class Project
{
    public int Id { get; set; }

    [Required]
    [MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Description { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<ProjectMember> Members { get; set; } = [];
    public ICollection<DailyReport> DailyReports { get; set; } = [];
    public ICollection<Issue> Issues { get; set; } = [];
}