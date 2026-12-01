using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Bson;
using FleetVision.Application.Interfaces;
using FleetVision.Core.Entities;
using FleetVision.Infrastructure.Mongo;

namespace FleetVision.Infrastructure.Data;

public static class DatabaseConfigurationExtensions
{
    public static bool IsUsingMongoDb { get; private set; }

    public static IServiceCollection AddFleetVisionDatabase(this IServiceCollection services, IConfiguration configuration)
    {
        var preferredProvider = configuration.GetValue<string>("DatabaseProvider") ?? "MongoDB";
        var mongoConn = configuration.GetValue<string>("MongoDbSettings:ConnectionString") ?? "mongodb://localhost:27017";
        var mongoDbName = configuration.GetValue<string>("MongoDbSettings:DatabaseName") ?? "FleetVisionDb";

        bool useMongo = preferredProvider.Equals("MongoDB", StringComparison.OrdinalIgnoreCase);

        if (useMongo)
        {
            try
            {
                var mongoCtx = new MongoDbContext(mongoConn, mongoDbName);
                // Quick ping check with 2s timeout
                var pingTask = mongoCtx.Database.RunCommandAsync<BsonDocument>(new BsonDocument("ping", 1));
                if (pingTask.Wait(TimeSpan.FromSeconds(2)))
                {
                    IsUsingMongoDb = true;
                    services.AddSingleton(mongoCtx);
                    services.AddScoped<IFleetDataStore, MongoFleetDataStore>();

                    // Configure ASP.NET Core Identity backed directly by MongoDB collections
                    services.AddIdentity<ApplicationUser, IdentityRole>(ConfigureIdentityOptions)
                        .AddUserStore<MongoUserStore>()
                        .AddRoleStore<MongoRoleStore>()
                        .AddDefaultTokenProviders();

                    return services;
                }
            }
            catch
            {
                // Fall back to relational EF Core provider if MongoDB is unreachable
            }
        }

        IsUsingMongoDb = false;

        var sqlServerConn = configuration.GetConnectionString("SqlServerConnection");
        var sqliteConn = configuration.GetConnectionString("SqliteConnection") ?? "Data Source=fleetvision.db";
        bool useSqlServer = preferredProvider.Equals("SqlServer", StringComparison.OrdinalIgnoreCase);

        if (useSqlServer && !string.IsNullOrWhiteSpace(sqlServerConn))
        {
            try
            {
                var builder = new SqlConnectionStringBuilder(sqlServerConn) { ConnectTimeout = 2 };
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
            services.AddDbContext<ApplicationDbContext>(options =>
                options.UseSqlite(sqliteConn, sqlite =>
                {
                    sqlite.MigrationsAssembly("FleetVision.Infrastructure");
                }));
        }

        services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<ApplicationDbContext>());
        services.AddScoped<IFleetDataStore, EfFleetDataStore>();

        services.AddIdentity<ApplicationUser, IdentityRole>(ConfigureIdentityOptions)
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddDefaultTokenProviders();

        return services;
    }

    private static void ConfigureIdentityOptions(IdentityOptions options)
    {
        options.Password.RequireDigit = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireUppercase = false;
        options.Password.RequireNonAlphanumeric = false;
        options.Password.RequiredLength = 6;
        options.User.RequireUniqueEmail = true;
    }
}
