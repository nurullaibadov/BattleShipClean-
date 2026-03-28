using BattleshipGame.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace BattleshipGame.Infrastructure;

/// <summary>
/// Allows `dotnet ef migrations add` to work when run from the API project
/// pointing to the Infrastructure project.
/// </summary>
public class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        // Walk up to find appsettings.json (works from both project roots)
        var basePath = Directory.GetCurrentDirectory();
        var apiSettingsPath = Path.Combine(basePath, "..", "BattleshipGame.API");
        if (!Directory.Exists(apiSettingsPath))
            apiSettingsPath = basePath;

        var config = new ConfigurationBuilder()
            .SetBasePath(apiSettingsPath)
            .AddJsonFile("appsettings.json", optional: false)
            .AddJsonFile("appsettings.Development.json", optional: true)
            .AddEnvironmentVariables()
            .Build();

        var connectionString = config.GetConnectionString("DefaultConnection")
            ?? "Server=localhost,1433;Database=BattleshipGameDb;User Id=sa;Password=YourStrong@Password123;TrustServerCertificate=True;";

        var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
        optionsBuilder.UseSqlServer(connectionString,
            sql => sql.MigrationsAssembly("BattleshipGame.Infrastructure"));

        return new AppDbContext(optionsBuilder.Build());
    }
}
