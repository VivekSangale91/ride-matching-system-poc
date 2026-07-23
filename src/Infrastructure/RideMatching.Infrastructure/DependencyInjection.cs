using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using RideMatching.Application.Common.Interfaces;
using RideMatching.Infrastructure.BackgroundServices;
using RideMatching.Infrastructure.Persistence;
using RideMatching.Infrastructure.Services;

namespace RideMatching.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructureServices(this IServiceCollection services, IConfiguration configuration)
    {
        string connectionString = configuration.GetConnectionString("DefaultConnection") ?? "Data Source=RideMatching.db";

        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseSqlite(connectionString));

        services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<ApplicationDbContext>());
        services.AddScoped<IDriverRepository, DriverRepository>();
        services.AddScoped<IRiderRepository, RiderRepository>();
        services.AddScoped<IRideRequestRepository, RideRequestRepository>();

        services.AddSingleton<ISpatialIndexService, InMemorySpatialIndexService>();
        services.AddSingleton<IIdempotencyService, InMemoryIdempotencyService>();
        services.AddSingleton<IMatchingChannel, MatchingChannel>();

        services.AddScoped<IRideMatchingEngine, RideMatchingEngine>();
        services.AddHostedService<RideMatchingBackgroundWorker>();

        return services;
    }
}
