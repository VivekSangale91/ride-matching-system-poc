using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using RideMatching.Api;
using RideMatching.Application.DTOs;
using RideMatching.Domain.Enums;
using RideMatching.Infrastructure.Persistence;
using Xunit;

namespace RideMatching.IntegrationTests;

public class RideMatchingIntegrationTests : IClassFixture<WebApplicationFactory<Program>>, IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;

    public RideMatchingIntegrationTests(WebApplicationFactory<Program> factory)
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();

        _factory = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                var optionsDescriptor = services.SingleOrDefault(d => d.ServiceType == typeof(DbContextOptions<ApplicationDbContext>));
                if (optionsDescriptor != null) services.Remove(optionsDescriptor);

                var genericOptionsDescriptor = services.SingleOrDefault(d => d.ServiceType == typeof(DbContextOptions));
                if (genericOptionsDescriptor != null) services.Remove(genericOptionsDescriptor);

                var contextDescriptor = services.SingleOrDefault(d => d.ServiceType == typeof(ApplicationDbContext));
                if (contextDescriptor != null) services.Remove(contextDescriptor);

                services.AddDbContext<ApplicationDbContext>(options =>
                {
                    options.UseSqlite(_connection);
                });
            });
        });

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            db.Database.EnsureCreated();
        }

        _client = _factory.CreateClient();
    }

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (disposing)
        {
            _connection.Close();
            _connection.Dispose();
        }
    }

    [Fact]
    public async Task HealthCheck_ShouldReturnOk()
    {
        var response = await _client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task EndToEnd_RideMatching_Flow_ShouldSucceed()
    {
        // 1. Register Driver
        var driverPayload = new { name = "Integration Driver", phone = "+15550192834", vehicleDetails = "Tesla Model S" };
        var registerDriverResponse = await _client.PostAsJsonAsync("/api/v1/drivers", driverPayload);
        Assert.Equal(HttpStatusCode.Created, registerDriverResponse.StatusCode);
        var driver = await registerDriverResponse.Content.ReadFromJsonAsync<DriverDto>();
        Assert.NotNull(driver);

        // 2. Driver Location Update
        var locationPayload = new { latitude = 37.7749, longitude = -122.4194 };
        var locationReq = new HttpRequestMessage(HttpMethod.Patch, $"/api/v1/drivers/{driver.Id}/location")
        {
            Content = JsonContent.Create(locationPayload)
        };
        locationReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", $"driver-{driver.Id}");
        var locationResponse = await _client.SendAsync(locationReq);
        Assert.Equal(HttpStatusCode.OK, locationResponse.StatusCode);

        // 3. Driver Go Online
        var statusReq = new HttpRequestMessage(HttpMethod.Patch, $"/api/v1/drivers/{driver.Id}/status")
        {
            Content = JsonContent.Create(DriverStatus.Online)
        };
        statusReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", $"driver-{driver.Id}");
        var statusResponse = await _client.SendAsync(statusReq);
        Assert.Equal(HttpStatusCode.OK, statusResponse.StatusCode);

        // 4. Register Rider
        var riderPayload = new { name = "Integration Rider", phone = "+15559876543", email = "integration.rider@example.com" };
        var registerRiderResponse = await _client.PostAsJsonAsync("/api/v1/riders", riderPayload);
        Assert.Equal(HttpStatusCode.Created, registerRiderResponse.StatusCode);
        var rider = await registerRiderResponse.Content.ReadFromJsonAsync<RiderDto>();
        Assert.NotNull(rider);

        // 5. Create Ride Request with Idempotency Key
        var createRidePayload = new
        {
            riderId = rider.Id,
            pickupLatitude = 37.7750,
            pickupLongitude = -122.4195,
            dropoffLatitude = 37.7850,
            dropoffLongitude = -122.4095
        };

        var createRideReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/rides")
        {
            Content = JsonContent.Create(createRidePayload)
        };
        createRideReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", $"rider-{rider.Id}");
        createRideReq.Headers.Add("X-Idempotency-Key", $"integration-test-key-{Guid.NewGuid()}");

        var createRideResponse = await _client.SendAsync(createRideReq);
        Assert.Equal(HttpStatusCode.Created, createRideResponse.StatusCode);
        var ride = await createRideResponse.Content.ReadFromJsonAsync<RideRequestDto>();
        Assert.NotNull(ride);

        // 6. Get Ride Status
        var getRideReq = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/rides/{ride.Id}");
        getRideReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", $"rider-{rider.Id}");
        var getRideResponse = await _client.SendAsync(getRideReq);
        Assert.Equal(HttpStatusCode.OK, getRideResponse.StatusCode);
        var currentRideState = await getRideResponse.Content.ReadFromJsonAsync<RideRequestDto>();
        Assert.NotNull(currentRideState);

        // 7. Driver Accept Ride (if not already auto-matched)
        if (currentRideState.Status == RideStatus.Requested || currentRideState.Status == RideStatus.DriverAssigned)
        {
            var acceptPayload = new { driverId = driver.Id };
            var acceptReq = new HttpRequestMessage(HttpMethod.Patch, $"/api/v1/rides/{ride.Id}/accept")
            {
                Content = JsonContent.Create(acceptPayload)
            };
            acceptReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", $"driver-{driver.Id}");
            var acceptResponse = await _client.SendAsync(acceptReq);
            Assert.True(acceptResponse.IsSuccessStatusCode);
        }

        // 8. Driver Complete Ride
        var completePayload = new { driverId = driver.Id, finalFare = 18.50m };
        var completeReq = new HttpRequestMessage(HttpMethod.Patch, $"/api/v1/rides/{ride.Id}/complete")
        {
            Content = JsonContent.Create(completePayload)
        };
        completeReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", $"driver-{driver.Id}");
        var completeResponse = await _client.SendAsync(completeReq);
        Assert.Equal(HttpStatusCode.OK, completeResponse.StatusCode);
        var completedRide = await completeResponse.Content.ReadFromJsonAsync<RideRequestDto>();
        Assert.NotNull(completedRide);
        Assert.Equal(RideStatus.Completed, completedRide.Status);
    }

    [Fact]
    public async Task ProtectedEndpoint_WithoutAuthHeader_ShouldReturnUnauthorized()
    {
        var request = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/drivers/{Guid.NewGuid()}");
        var response = await _client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Idempotency_DuplicateRequest_ShouldReturnCachedResponse()
    {
        var riderPayload = new { name = "Idempotency Rider", phone = "+15559876543", email = "idempotency@example.com" };
        var registerRiderResponse = await _client.PostAsJsonAsync("/api/v1/riders", riderPayload);
        Assert.Equal(HttpStatusCode.Created, registerRiderResponse.StatusCode);
        var rider = await registerRiderResponse.Content.ReadFromJsonAsync<RiderDto>();
        Assert.NotNull(rider);

        string key = $"idempotency-key-{Guid.NewGuid()}";
        var createRidePayload = new
        {
            riderId = rider.Id,
            pickupLatitude = 37.7750,
            pickupLongitude = -122.4195,
            dropoffLatitude = 37.7850,
            dropoffLongitude = -122.4095
        };

        var req1 = new HttpRequestMessage(HttpMethod.Post, "/api/v1/rides")
        {
            Content = JsonContent.Create(createRidePayload)
        };
        req1.Headers.Authorization = new AuthenticationHeaderValue("Bearer", $"rider-{rider.Id}");
        req1.Headers.Add("X-Idempotency-Key", key);

        var resp1 = await _client.SendAsync(req1);
        Assert.Equal(HttpStatusCode.Created, resp1.StatusCode);
        var body1 = await resp1.Content.ReadAsStringAsync();

        var req2 = new HttpRequestMessage(HttpMethod.Post, "/api/v1/rides")
        {
            Content = JsonContent.Create(createRidePayload)
        };
        req2.Headers.Authorization = new AuthenticationHeaderValue("Bearer", $"rider-{rider.Id}");
        req2.Headers.Add("X-Idempotency-Key", key);

        var resp2 = await _client.SendAsync(req2);
        Assert.Equal(HttpStatusCode.OK, resp2.StatusCode);
        var body2 = await resp2.Content.ReadAsStringAsync();

        Assert.Equal(body1, body2);
    }
}
