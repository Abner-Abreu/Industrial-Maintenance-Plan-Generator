namespace IndustrialPlanGenerator.Data.Postgres;

using IndustrialPlanGenerator.Domain.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Extension methods for registering PostgreSQL data layer services.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Adds PostgreSQL data layer services (DbContext, UnitOfWork, repositories).
    /// </summary>
    /// <param name="services">Service collection.</param>
    /// <param name="configuration">Application configuration with 'Postgres' connection string.</param>
    /// <returns>The service collection for chaining.</returns>
    /// <exception cref="InvalidOperationException">Thrown when 'Postgres' connection string is missing.</exception>
    public static IServiceCollection AddPostgresData(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Postgres") 
            ?? throw new InvalidOperationException("Connection string 'Postgres' not found.");

        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(
                connectionString, 
                npgsqlOptions => npgsqlOptions.EnableRetryOnFailure()));

        services.AddScoped<IUnitOfWork, UnitOfWork>();

        return services;
    }
}