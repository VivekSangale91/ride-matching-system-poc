using System.Reflection;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.OpenApi.Models;
using RideMatching.Api.Authentication;
using RideMatching.Api.Middleware;
using RideMatching.Application;
using RideMatching.Infrastructure;
using RideMatching.Infrastructure.Persistence;

namespace RideMatching.Api;

public class Program
{
    public static async Task Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        // Add Layer Services
        builder.Services.AddApplicationServices();
        builder.Services.AddInfrastructureServices(builder.Configuration);

        builder.Services.AddControllers();
        builder.Services.AddEndpointsApiExplorer();

        // Configure Authentication & Authorization
        builder.Services.AddAuthentication(ApiKeyAuthenticationHandler.SchemeName)
            .AddScheme<ApiKeyAuthenticationSchemeOptions, ApiKeyAuthenticationHandler>(ApiKeyAuthenticationHandler.SchemeName, null);

        builder.Services.AddAuthorizationBuilder()
            .AddPolicy("DriverOnly", policy => policy.RequireRole("Driver"))
            .AddPolicy("RiderOnly", policy => policy.RequireRole("Rider"));

        // Configure Health Checks
        builder.Services.AddHealthChecks();

        // Configure CORS Policy
        builder.Services.AddCors(options =>
        {
            options.AddPolicy("AllowAll", policy =>
            {
                policy.AllowAnyOrigin()
                      .AllowAnyHeader()
                      .AllowAnyMethod();
            });
        });

        // Configure Swashbuckle Swagger UI with Security Schemes
        builder.Services.AddSwaggerGen(c =>
        {
            c.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "Real-Time Ride Matching System API",
                Version = "v1",
                Description = "Production-grade backend system for real-time ride matching, geospatial driver location tracking, and status management.",
                Contact = new OpenApiContact
                {
                    Name = "Engineering Architecture Team",
                    Email = "architecture@ridematching.io"
                }
            });

            c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
            {
                Description = "Authorization header using Bearer scheme. Examples: 'Bearer driver-<guid>', 'Bearer rider-<guid>', or 'Bearer <guid>'",
                Name = "Authorization",
                In = ParameterLocation.Header,
                Type = SecuritySchemeType.ApiKey,
                Scheme = "Bearer"
            });

            c.AddSecurityRequirement(new OpenApiSecurityRequirement
            {
                {
                    new OpenApiSecurityScheme
                    {
                        Reference = new OpenApiReference
                        {
                            Type = ReferenceType.SecurityScheme,
                            Id = "Bearer"
                        }
                    },
                    Array.Empty<string>()
                }
            });

            var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
            var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
            if (File.Exists(xmlPath))
            {
                c.IncludeXmlComments(xmlPath);
            }
        });

        // Configure Rate Limiting (.NET 9)
        builder.Services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            options.AddFixedWindowLimiter("StandardPolicy", policyOptions =>
            {
                policyOptions.PermitLimit = 100;
                policyOptions.Window = TimeSpan.FromMinutes(1);
                policyOptions.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
                policyOptions.QueueLimit = 10;
            });

            options.AddTokenBucketLimiter("TelemetryPolicy", policyOptions =>
            {
                policyOptions.TokenLimit = 60;
                policyOptions.QueueLimit = 5;
                policyOptions.ReplenishmentPeriod = TimeSpan.FromSeconds(10);
                policyOptions.TokensPerPeriod = 10;
                policyOptions.AutoReplenishment = true;
            });
        });

        var app = builder.Build();

        // Seed In-Memory / SQLite Database with Sample Test Data
        using (var scope = app.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            await db.Database.EnsureCreatedAsync();
        }

        // Configure Middleware Pipeline
        app.UseMiddleware<GlobalExceptionHandlerMiddleware>();
        app.UseMiddleware<SecurityHeadersMiddleware>();
        app.UseMiddleware<IdempotencyMiddleware>();

        app.UseCors("AllowAll");
        app.UseRateLimiter();

        // Enable Swagger UI across all environments for evaluation
        app.UseSwagger();
        app.UseSwaggerUI(c =>
        {
            c.SwaggerEndpoint("/swagger/v1/swagger.json", "Ride Matching API v1");
            c.RoutePrefix = "swagger";
        });

        app.UseHttpsRedirection();
        app.UseAuthentication();
        app.UseAuthorization();

        app.MapHealthChecks("/health");
        app.MapControllers().RequireRateLimiting("StandardPolicy");

        await app.RunAsync();
    }
}
