using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using RideMatching.Domain.Entities;
using RideMatching.Domain.Enums;
using RideMatching.Domain.ValueObjects;
using RideMatching.Infrastructure.Persistence;
using Xunit;

namespace RideMatching.UnitTests.InfrastructureTests;

public class RepositoryTests
{
    private static ApplicationDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        return new ApplicationDbContext(options);
    }

    [Fact]
    public async Task DriverRepository_AddAndGetById_ShouldPersistDriver()
    {
        using var context = CreateDbContext();
        var repo = new DriverRepository(context);

        var driver = new Driver(Guid.NewGuid(), "Jane Driver", "+1234567890", "Toyota Camry");
        await repo.AddDriverAsync(driver);
        await context.SaveChangesAsync();

        var fetched = await repo.GetDriverByIdAsync(driver.Id);
        fetched.Should().NotBeNull();
        fetched!.Name.Should().Be("Jane Driver");
    }

    [Fact]
    public async Task DriverRepository_GetDriversByIdsAsync_ShouldReturnBatchDrivers()
    {
        using var context = CreateDbContext();
        var repo = new DriverRepository(context);

        var driver1 = new Driver(Guid.NewGuid(), "Driver One", "+111", "Car 1");
        var driver2 = new Driver(Guid.NewGuid(), "Driver Two", "+222", "Car 2");

        await repo.AddDriverAsync(driver1);
        await repo.AddDriverAsync(driver2);
        await context.SaveChangesAsync();

        var fetchedList = await repo.GetDriversByIdsAsync(new[] { driver1.Id, driver2.Id });
        fetchedList.Should().HaveCount(2);
    }

    [Fact]
    public async Task RiderRepository_AddAndGetById_ShouldPersistRider()
    {
        using var context = CreateDbContext();
        var repo = new RiderRepository(context);

        var rider = new Rider(Guid.NewGuid(), "Sam Rider", "+19998887777", "sam@example.com");
        await repo.AddRiderAsync(rider);
        await context.SaveChangesAsync();

        var fetched = await repo.GetRiderByIdAsync(rider.Id);
        fetched.Should().NotBeNull();
        fetched!.Name.Should().Be("Sam Rider");
    }

    [Fact]
    public async Task RideRequestRepository_GetPendingRidesAsync_ShouldReturnPaginatedPendingRides()
    {
        using var context = CreateDbContext();
        var repo = new RideRequestRepository(context);

        var rider = new Rider(Guid.NewGuid(), "Sam Rider", "+19998887777", "sam@example.com");
        context.Riders.Add(rider);

        var ride1 = new RideRequest(rider.Id, new Location(37.77, -122.41), new Location(37.78, -122.42));
        var ride2 = new RideRequest(rider.Id, new Location(37.77, -122.41), new Location(37.79, -122.43));

        await repo.AddRideAsync(ride1);
        await repo.AddRideAsync(ride2);
        await context.SaveChangesAsync();

        var pending = await repo.GetPendingRidesAsync(page: 1, pageSize: 10);
        pending.Should().HaveCount(2);
    }
}
