using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SiteDiary.Data.Entities;

namespace SiteDiary.Data;

public class AppDbContext : IdentityDbContext<ApplicationUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Project> Projects => Set<Project>();
    public DbSet<ProjectMember> ProjectMembers => Set<ProjectMember>();
    public DbSet<DailyReport> DailyReports => Set<DailyReport>();
    public DbSet<Issue> Issues => Set<Issue>();
    public DbSet<IssuePhoto> IssuePhotos => Set<IssuePhoto>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ApplicationUser>(entity =>
        {
            entity.Property(u => u.FullName)
                  .IsRequired()
                  .HasMaxLength(100);
        });

        builder.Entity<Project>(entity =>
        {
            entity.Property(p => p.Name)
                  .IsRequired()
                  .HasMaxLength(150);

            entity.HasIndex(p => p.Name)
                  .IsUnique();

            entity.Property(p => p.Description)
                  .HasMaxLength(500);

            entity.Property(p => p.IsActive)
                  .HasDefaultValue(true);

            entity.Property(p => p.CreatedAt)
                  .HasDefaultValueSql("CURRENT_TIMESTAMP");
        });

        builder.Entity<ProjectMember>(entity =>
        {
            entity.HasKey(pm => new { pm.ProjectId, pm.UserId });

            entity.HasIndex(pm => pm.UserId);

            entity.HasOne(pm => pm.Project)
                  .WithMany(p => p.Members)
                  .HasForeignKey(pm => pm.ProjectId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(pm => pm.User)
                  .WithMany()
                  .HasForeignKey(pm => pm.UserId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<DailyReport>(entity =>
        {
            entity.ToTable(t => t.HasCheckConstraint(
                "CK_DailyReports_WorkerCount",
                "[WorkerCount] BETWEEN 0 AND 10000"));

            entity.Property(r => r.CompletedActivities)
                  .IsRequired()
                  .HasMaxLength(2000);

            entity.Property(r => r.SiteNotes)
                  .HasMaxLength(2000);

            entity.Property(r => r.CreatedAt)
                  .HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasIndex(r => new { r.ProjectId, r.ReportDate })
                  .IsUnique();

            entity.HasOne(r => r.Project)
                  .WithMany(p => p.DailyReports)
                  .HasForeignKey(r => r.ProjectId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(r => r.CreatedByUser)
                  .WithMany()
                  .HasForeignKey(r => r.CreatedByUserId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Issue>(entity =>
        {
            entity.ToTable(t => t.HasCheckConstraint(
                "CK_Issues_Status",
                "[Status] IN (0, 1, 2)"));

            entity.Property(i => i.Title)
                  .IsRequired()
                  .HasMaxLength(150);

            entity.Property(i => i.Description)
                  .IsRequired()
                  .HasMaxLength(2000);

            entity.Property(i => i.Status)
                  .HasConversion<byte>()
                  .HasDefaultValue(IssueStatus.Open);

            entity.Property(i => i.CreatedAt)
                  .HasDefaultValueSql("CURRENT_TIMESTAMP");

            if (Database.IsSqlServer())
            {
                entity.Property(i => i.RowVersion)
                      .IsRowVersion();
            }
            else
            {
                entity.Property(i => i.RowVersion)
                      .IsConcurrencyToken()
                      .ValueGeneratedNever();
            }

            entity.HasIndex(i => new { i.ProjectId, i.Status });
            entity.HasIndex(i => i.ReportId);

            entity.HasOne(i => i.Project)
                  .WithMany(p => p.Issues)
                  .HasForeignKey(i => i.ProjectId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(i => i.Report)
                  .WithMany(r => r.Issues)
                  .HasForeignKey(i => i.ReportId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(i => i.CreatedByUser)
                  .WithMany()
                  .HasForeignKey(i => i.CreatedByUserId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(i => i.UpdatedByUser)
                  .WithMany()
                  .HasForeignKey(i => i.UpdatedByUserId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<IssuePhoto>(entity =>
        {
            entity.ToTable(t =>
            {
                t.HasCheckConstraint(
                    "CK_IssuePhotos_ContentType",
                    "[ContentType] IN ('image/jpeg', 'image/png')");
                t.HasCheckConstraint(
                    "CK_IssuePhotos_SizeBytes",
                    "[SizeBytes] BETWEEN 1 AND 5242880");
            });

            entity.Property(ph => ph.StoredFileName)
                  .IsRequired()
                  .HasMaxLength(100);

            entity.HasIndex(ph => ph.StoredFileName)
                  .IsUnique();

            entity.Property(ph => ph.OriginalFileName)
                  .IsRequired()
                  .HasMaxLength(200);

            entity.Property(ph => ph.ContentType)
                  .IsRequired()
                  .HasMaxLength(50);

            entity.Property(ph => ph.UploadedAt)
                  .HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasOne(ph => ph.Issue)
                  .WithMany(i => i.Photos)
                  .HasForeignKey(ph => ph.IssueId)
                  .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
