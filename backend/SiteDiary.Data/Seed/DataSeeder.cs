using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SiteDiary.Data.Entities;

namespace SiteDiary.Data.Seed;

public static class DataSeeder
{
    public static async Task SeedAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var services = scope.ServiceProvider;

        var db = services.GetRequiredService<AppDbContext>();
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

        await db.Database.MigrateAsync();

        // 1. Seed Roles
        string[] roles = ["SiteEngineer", "ProjectManager"];
        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        // 2. Seed Demo Users
        var engineer1 = await EnsureUserAsync(
            userManager,
            "engineer1@sitediary.local",
            "Ahmad Khalil",
            "Demo@12345!",
            "SiteEngineer");

        var engineer2 = await EnsureUserAsync(
            userManager,
            "engineer2@sitediary.local",
            "Sara Mansour",
            "Demo@12345!",
            "SiteEngineer");

        var manager = await EnsureUserAsync(
            userManager,
            "manager@sitediary.local",
            "Rami Haddad",
            "Demo@12345!",
            "ProjectManager");

        // 3. Seed Projects
        if (!await db.Projects.AnyAsync())
        {
            var buildingA = new Project
            {
                Name = "Building A",
                Description = "Commercial 6-floor structural and MEP construction in Beirut.",
                IsActive = true,
                CreatedAt = DateTime.UtcNow.AddDays(-14)
            };

            var bridgeProject = new Project
            {
                Name = "Bridge Renovation",
                Description = "Structural reinforcement and deck resurfacing project.",
                IsActive = true,
                CreatedAt = DateTime.UtcNow.AddDays(-10)
            };

            var warehouse = new Project
            {
                Name = "Warehouse Extension",
                Description = "Completed storage expansion (archived).",
                IsActive = false,
                CreatedAt = DateTime.UtcNow.AddDays(-60)
            };

            db.Projects.AddRange(buildingA, bridgeProject, warehouse);
            await db.SaveChangesAsync();

            // 4. Seed Project Memberships
            db.ProjectMembers.AddRange(
                new ProjectMember { ProjectId = buildingA.Id, UserId = engineer1.Id },
                new ProjectMember { ProjectId = buildingA.Id, UserId = manager.Id },
                new ProjectMember { ProjectId = bridgeProject.Id, UserId = engineer2.Id },
                new ProjectMember { ProjectId = bridgeProject.Id, UserId = manager.Id },
                new ProjectMember { ProjectId = warehouse.Id, UserId = manager.Id }
            );
            await db.SaveChangesAsync();

            // 5. Seed Sample Daily Reports
            var report1 = new DailyReport
            {
                ProjectId = buildingA.Id,
                ReportDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-2)),
                CompletedActivities = "Completed formwork and rebar inspection for Level 2 slab.",
                WorkerCount = 18,
                SiteNotes = "Material delivery arrived on schedule at 08:30.",
                CreatedByUserId = engineer1.Id,
                CreatedAt = DateTime.UtcNow.AddDays(-2)
            };

            var report2 = new DailyReport
            {
                ProjectId = buildingA.Id,
                ReportDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-1)),
                CompletedActivities = "Poured concrete for Level 2 slab and started curing process.",
                WorkerCount = 22,
                SiteNotes = "Mild weather; concrete slump tests passed.",
                CreatedByUserId = engineer1.Id,
                CreatedAt = DateTime.UtcNow.AddDays(-1)
            };

            var report3 = new DailyReport
            {
                ProjectId = bridgeProject.Id,
                ReportDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-1)),
                CompletedActivities = "Removed damaged expansion joints on the north abutment.",
                WorkerCount = 14,
                SiteNotes = "Traffic diversion signs verified.",
                CreatedByUserId = engineer2.Id,
                CreatedAt = DateTime.UtcNow.AddDays(-1)
            };

            db.DailyReports.AddRange(report1, report2, report3);
            await db.SaveChangesAsync();

            // 6. Seed Sample Issues
            db.Issues.AddRange(
                new Issue
                {
                    ProjectId = buildingA.Id,
                    ReportId = report2.Id,
                    Title = "Minor honeycombing on north column C4",
                    Description = "Surface honeycombing observed after stripping column C4 formwork; requires repair mortar.",
                    Status = IssueStatus.Open,
                    CreatedByUserId = engineer1.Id,
                    CreatedAt = DateTime.UtcNow.AddDays(-1)
                },
                new Issue
                {
                    ProjectId = bridgeProject.Id,
                    ReportId = report3.Id,
                    Title = "Delayed waterproofing membrane shipment",
                    Description = "Supplier postponed delivery by 48 hours; rescheduling deck sealing.",
                    Status = IssueStatus.InProgress,
                    CreatedByUserId = engineer2.Id,
                    CreatedAt = DateTime.UtcNow.AddDays(-1),
                    UpdatedByUserId = manager.Id,
                    UpdatedAt = DateTime.UtcNow.AddHours(-6)
                }
            );
            await db.SaveChangesAsync();
        }
    }

    private static async Task<ApplicationUser> EnsureUserAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        string fullName,
        string password,
        string role)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                FullName = fullName,
                EmailConfirmed = true
            };

            var result = await userManager.CreateAsync(user, password);
            if (!result.Succeeded)
            {
                var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                throw new InvalidOperationException($"Failed to seed user '{email}': {errors}");
            }
        }

        if (!await userManager.IsInRoleAsync(user, role))
        {
            await userManager.AddToRoleAsync(user, role);
        }

        return user;
    }
}