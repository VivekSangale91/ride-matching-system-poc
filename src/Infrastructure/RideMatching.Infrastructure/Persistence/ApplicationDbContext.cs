using MediatR;
using Microsoft.EntityFrameworkCore;
using RideMatching.Application.Common.Interfaces;
using RideMatching.Domain.Entities;
using RideMatching.Domain.Events;

namespace RideMatching.Infrastructure.Persistence;

public class ApplicationDbContext : DbContext, IUnitOfWork
{
    private readonly IPublisher? _publisher;

    public DbSet<Driver> Drivers => Set<Driver>();
    public DbSet<Rider> Riders => Set<Rider>();
    public DbSet<RideRequest> RideRequests => Set<RideRequest>();

    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options, IPublisher? publisher = null)
        : base(options)
    {
        _publisher = publisher;
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var rideRequests = ChangeTracker
            .Entries<RideRequest>()
            .Select(e => e.Entity)
            .Where(e => e.DomainEvents.Count > 0)
            .ToList();

        var domainEvents = rideRequests.SelectMany(r => r.DomainEvents).ToList();

        foreach (var rideRequest in rideRequests)
        {
            rideRequest.ClearDomainEvents();
        }

        int result = await base.SaveChangesAsync(cancellationToken);

        if (_publisher != null)
        {
            foreach (var domainEvent in domainEvents)
            {
                await _publisher.Publish(domainEvent, cancellationToken);
            }
        }

        return result;
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Driver Entity Configuration
        modelBuilder.Entity<Driver>(builder =>
        {
            builder.HasKey(d => d.Id);
            builder.Property(d => d.Name).IsRequired().HasMaxLength(100);
            builder.Property(d => d.Phone).IsRequired().HasMaxLength(20);
            builder.Property(d => d.VehicleDetails).HasMaxLength(200);
            builder.Property(d => d.Status).IsRequired();

            builder.OwnsOne(d => d.CurrentLocation, loc =>
            {
                loc.Property(l => l.Latitude).HasColumnName("CurrentLatitude");
                loc.Property(l => l.Longitude).HasColumnName("CurrentLongitude");
            });

            builder.Property(d => d.Version).IsConcurrencyToken();
            builder.HasIndex(d => d.Status);
        });

        // Rider Entity Configuration
        modelBuilder.Entity<Rider>(builder =>
        {
            builder.HasKey(r => r.Id);
            builder.Property(r => r.Name).IsRequired().HasMaxLength(100);
            builder.Property(r => r.Phone).IsRequired().HasMaxLength(20);
            builder.Property(r => r.Email).HasMaxLength(100);

            builder.Property(r => r.Version).IsConcurrencyToken();
        });

        // RideRequest Aggregate Configuration
        modelBuilder.Entity<RideRequest>(builder =>
        {
            builder.HasKey(r => r.Id);
            builder.Property(r => r.RiderId).IsRequired();
            builder.Property(r => r.Status).IsRequired();
            builder.Property(r => r.EstimatedFare).HasPrecision(18, 2);
            builder.Property(r => r.ActualFare).HasPrecision(18, 2);
            builder.Property(r => r.CancellationReason).HasMaxLength(250);

            builder.OwnsOne(r => r.PickupLocation, loc =>
            {
                loc.Property(l => l.Latitude).HasColumnName("PickupLatitude");
                loc.Property(l => l.Longitude).HasColumnName("PickupLongitude");
            });

            builder.OwnsOne(r => r.DropoffLocation, loc =>
            {
                loc.Property(l => l.Latitude).HasColumnName("DropoffLatitude");
                loc.Property(l => l.Longitude).HasColumnName("DropoffLongitude");
            });

            builder.Property(r => r.Version).IsConcurrencyToken();
            builder.HasIndex(r => new { r.Status, r.RequestedAtUtc });
            builder.HasIndex(r => r.RiderId);

            builder.Ignore(r => r.DomainEvents);
        });
    }
}
