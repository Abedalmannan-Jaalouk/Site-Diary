using System.ComponentModel.DataAnnotations;

namespace SiteDiary.Data.Entities;

public class IssuePhoto
{
    public int Id { get; set; }

    public int IssueId { get; set; }
    public Issue Issue { get; set; } = null!;

    [Required]
    [MaxLength(100)]
    public string StoredFileName { get; set; } = string.Empty;

    [Required]
    [MaxLength(200)]
    public string OriginalFileName { get; set; } = string.Empty;

    [Required]
    [MaxLength(50)]
    public string ContentType { get; set; } = string.Empty;

    [Range(1, 5242880)]
    public int SizeBytes { get; set; }

    public DateTime UploadedAt { get; set; } = DateTime.UtcNow;
}