using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using FleetVision.Application.Interfaces;

namespace FleetVision.Infrastructure.Data;

public static class DatabaseConfigurationExtensions
{
    public static IServiceCollection AddFleetVisionDatabase(this IServiceCollection services, IConfiguration configuration)
    {
        var preferredProvider = configuration.GetValue<string>("DatabaseProvider") ?? "SqlServer";
        var sqlServerConn = configuration.GetConnectionString("SqlServerConnection");
        var sqliteConn = configuration.GetConnectionString("SqliteConnection") ?? "Data Source=fleetvision.db";

        bool useSqlServer = preferredProvider.Equals("SqlServer", StringComparison.OrdinalIgnoreCase);

        // Try connecting to SQL Server with a short timeout if SQL Server is preferred
        if (useSqlServer && !string.IsNullOrWhiteSpace(sqlServerConn))
        {
            try
            {
                var builder = new SqlConnectionStringBuilder(sqlServerConn)
                {
                    ConnectTimeout = 2 // 2 second timeout check
                };

                using var conn = new SqlConnection(builder.ConnectionString);
                conn.Open();
                useSqlServer = true;
            }
            catch
            {
                useSqlServer = false;
            }
        }
        else
        {
            useSqlServer = false;
        }

        if (useSqlServer)
        {
            services.AddDbContext<ApplicationDbContext>(options =>
                options.UseSqlServer(sqlServerConn, sql =>
                {
                    sql.MigrationsAssembly("FleetVision.Infrastructure");
                    sql.EnableRetryOnFailure(3, TimeSpan.FromSeconds(5), null);
                }));
        }
        else
        {
            // Cross-platform SQLite fallback for seamless execution on any macOS/Linux/Windows developer box
            services.AddDbContext<ApplicationDbContext>(options =>
                options.UseSqlite(sqliteConn, sqlite =>
                {
                    sqlite.MigrationsAssembly("FleetVision.Infrastructure");
                }));
        }

        services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<ApplicationDbContext>());

        return services;
    }
}
