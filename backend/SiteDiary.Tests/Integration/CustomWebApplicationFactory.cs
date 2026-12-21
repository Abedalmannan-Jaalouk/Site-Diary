using System.Data.Common;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using SiteDiary.Data;
using SiteDiary.Data.Entities;

namespace SiteDiary.Tests.Integration;

public class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    private DbConnection? _connection;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureServices(services =>
        {
            var descriptorsToRemove = services
                .Where(d =>
                    d.ServiceType == typeof(DbContextOptions<AppDbContext>) ||
                    d.ServiceType == typeof(DbConnection) ||
                    (d.ServiceType.IsGenericType &&
                     d.ServiceType.GetGenericTypeDefinition().Name.Contains("IDbContextOptionsConfiguration")))
                .ToList();

            foreach (var d in descriptorsToRemove)
                services.Remove(d);

            _connection = new SqliteConnection("DataSource=:memory:");
            _connection.Open();

            services.AddDbContext<AppDbContext>(options =>
            {
                options.UseSqlite(_connection);
                options.AddInterceptors(new SqliteRowVersionInterceptor());
            });

            var sp = services.BuildServiceProvider();
            using var scope = sp.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Database.EnsureCreated();

            SeedTestUsersAsync(scope.ServiceProvider).GetAwaiter().GetResult();
        });
    }

    private static async Task SeedTestUsersAsync(IServiceProvider services)
    {
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

        string[] roles = ["SiteEngineer", "ProjectManager"];
        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }

        const string engineerEmail = "engineer1@example.test";
        if (await userManager.FindByEmailAsync(engineerEmail) is null)
        {
            var engineer = new ApplicationUser
            {
                UserName = engineerEmail,
                Email = engineerEmail,
                FullName = "Site Engineer One",
                EmailConfirmed = true
            };
            await userManager.CreateAsync(engineer, "Test@12345!");
            await userManager.AddToRoleAsync(engineer, "SiteEngineer");
        }
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _connection?.Dispose();
        }
    }

    private sealed class SqliteRowVersionInterceptor : SaveChangesInterceptor
    {
        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
        {
            if (eventData.Context is null)
                return ValueTask.FromResult(result);

            foreach (var entry in eventData.Context.ChangeTracker.Entries<Issue>())
            {
                if (entry.State == EntityState.Added)
                {
                    var bytes = Guid.NewGuid().ToByteArray();
                    entry.Entity.RowVersion = bytes;
                    entry.Property(i => i.RowVersion).CurrentValue = bytes;
                }
                else if (entry.State == EntityState.Modified)
                {
                    var bytes = Guid.NewGuid().ToByteArray();
                    entry.Entity.RowVersion = bytes;
                    entry.Property(i => i.RowVersion).CurrentValue = bytes;
                    entry.Property(i => i.RowVersion).IsModified = true;
                }
            }

            return ValueTask.FromResult(result);
        }
    }
}

