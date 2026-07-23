using System.IO;
using System.Text;
using FluentAssertions;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using RideMatching.Api.Controllers;
using RideMatching.Api.Middleware;
using RideMatching.Application.DTOs;
using RideMatching.Application.Features.Drivers;
using RideMatching.Application.Features.Riders;
using RideMatching.Application.Features.Rides;
using RideMatching.Domain.Enums;
using RideMatching.Domain.Exceptions;
using Xunit;

namespace RideMatching.UnitTests.ApiTests;

public class ControllersAndMiddlewareTests
{
    private readonly Mock<ISender> _mediatorMock = new();

    [Fact]
    public async Task DriversController_RegisterDriver_ShouldReturnCreatedAtAction()
    {
        var controller = new DriversController(_mediatorMock.Object);
        var command = new RegisterDriverCommand("Alex", "+123", "Car");
        var dto = new DriverDto(Guid.NewGuid(), "Alex", "+123", "Car", DriverStatus.Offline, null, 5.0);

        _mediatorMock.Setup(m => m.Send(command, It.IsAny<CancellationToken>())).ReturnsAsync(dto);

        var result = await controller.RegisterDriver(command, CancellationToken.None);
        var created = result.Result.Should().BeOfType<CreatedAtActionResult>().Subject;
        created.Value.Should().Be(dto);
    }

    [Fact]
    public async Task RidersController_RegisterRider_ShouldReturnCreatedAtAction()
    {
        var controller = new RidersController(_mediatorMock.Object);
        var command = new RegisterRiderCommand("Bob", "+456", "bob@example.com");
        var dto = new RiderDto(Guid.NewGuid(), "Bob", "+456", "bob@example.com", 5.0);

        _mediatorMock.Setup(m => m.Send(command, It.IsAny<CancellationToken>())).ReturnsAsync(dto);

        var result = await controller.RegisterRider(command, CancellationToken.None);
        var created = result.Result.Should().BeOfType<CreatedAtActionResult>().Subject;
        created.Value.Should().Be(dto);
    }

    [Fact]
    public async Task RidesController_AcceptRide_ShouldReturnOkResult()
    {
        var controller = new RidesController(_mediatorMock.Object);
        var rideId = Guid.NewGuid();
        var driverId = Guid.NewGuid();
        var dto = new AcceptRideRequestDto(driverId);

        var rideDto = new RideRequestDto(
            rideId, Guid.NewGuid(), driverId,
            new LocationDto(37.77, -122.41), new LocationDto(37.78, -122.42),
            RideStatus.DriverAccepted, 15.0m, null, null,
            DateTime.UtcNow, DateTime.UtcNow, DateTime.UtcNow, null, null);

        _mediatorMock.Setup(m => m.Send(It.IsAny<AcceptRideCommand>(), It.IsAny<CancellationToken>())).ReturnsAsync(rideDto);

        var result = await controller.AcceptRide(rideId, dto, CancellationToken.None);
        var ok = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        ok.Value.Should().Be(rideDto);
    }

    [Fact]
    public async Task SecurityHeadersMiddleware_InvokeAsync_ShouldSetSecurityHeaders()
    {
        var httpContext = new DefaultHttpContext();
        var middleware = new SecurityHeadersMiddleware(innerContext => Task.CompletedTask);

        await middleware.InvokeAsync(httpContext);

        httpContext.Response.Headers["X-Content-Type-Options"].ToString().Should().Be("nosniff");
        httpContext.Response.Headers["X-Frame-Options"].ToString().Should().Be("DENY");
    }

    [Fact]
    public async Task GlobalExceptionHandlerMiddleware_DomainException_ShouldReturn422ProblemDetails()
    {
        var loggerMock = new Mock<ILogger<GlobalExceptionHandlerMiddleware>>();
        var middleware = new GlobalExceptionHandlerMiddleware(
            innerContext => throw new DomainException("Domain validation failed"),
            loggerMock.Object);

        var httpContext = new DefaultHttpContext();
        httpContext.Response.Body = new MemoryStream();

        await middleware.InvokeAsync(httpContext);

        httpContext.Response.StatusCode.Should().Be(StatusCodes.Status422UnprocessableEntity);

        httpContext.Response.Body.Seek(0, SeekOrigin.Begin);
        using var reader = new StreamReader(httpContext.Response.Body, Encoding.UTF8);
        string json = await reader.ReadToEndAsync();
        json.Should().Contain("Domain Rule Violation");
    }
}
