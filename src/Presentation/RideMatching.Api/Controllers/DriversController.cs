using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RideMatching.Application.DTOs;
using RideMatching.Application.Features.Drivers;
using RideMatching.Domain.Enums;

namespace RideMatching.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Produces("application/json")]
public class DriversController : ControllerBase
{
    private readonly ISender _mediator;

    public DriversController(ISender mediator)
    {
        _mediator = mediator;
    }

    /// <summary>
    /// Registers a new driver on the platform.
    /// </summary>
    /// <param name="command">Driver profile details</param>
    /// <param name="cancellationToken">Cancellation Token</param>
    /// <returns>Registered Driver profile</returns>
    [HttpPost]
    [AllowAnonymous]
    [ProducesResponseType(typeof(DriverDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<DriverDto>> RegisterDriver([FromBody] RegisterDriverCommand command, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(command, cancellationToken);
        return CreatedAtAction(nameof(GetDriverById), new { id = result.Id }, result);
    }

    /// <summary>
    /// Retrieves driver details by unique ID.
    /// </summary>
    /// <param name="id">Driver unique Identifier</param>
    /// <param name="cancellationToken">Cancellation Token</param>
    [HttpGet("{id:guid}")]
    [Authorize]
    [ProducesResponseType(typeof(DriverDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DriverDto>> GetDriverById(Guid id, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new GetDriverByIdQuery(id), cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Updates driver online/offline availability status.
    /// </summary>
    /// <param name="id">Driver unique Identifier</param>
    /// <param name="status">New availability status (Offline=0, Online=1, OnTrip=2)</param>
    /// <param name="cancellationToken">Cancellation Token</param>
    [HttpPatch("{id:guid}/status")]
    [Authorize]
    [ProducesResponseType(typeof(DriverDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<DriverDto>> UpdateStatus(Guid id, [FromBody] DriverStatus status, CancellationToken cancellationToken)
    {
        if (User?.Identity?.IsAuthenticated == true && !User.IsInRole("Admin"))
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!string.Equals(userId, id.ToString(), StringComparison.OrdinalIgnoreCase))
            {
                return Forbid();
            }
        }

        var result = await _mediator.Send(new UpdateDriverStatusCommand(id, status), cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Telemetry endpoint for drivers to stream real-time location updates.
    /// </summary>
    /// <param name="id">Driver unique Identifier</param>
    /// <param name="location">Latitude and Longitude payload</param>
    /// <param name="cancellationToken">Cancellation Token</param>
    [HttpPatch("{id:guid}/location")]
    [Authorize]
    [ProducesResponseType(typeof(DriverDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DriverDto>> UpdateLocation(Guid id, [FromBody] LocationDto location, CancellationToken cancellationToken)
    {
        if (User?.Identity?.IsAuthenticated == true && !User.IsInRole("Admin"))
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!string.Equals(userId, id.ToString(), StringComparison.OrdinalIgnoreCase))
            {
                return Forbid();
            }
        }

        var result = await _mediator.Send(new UpdateDriverLocationCommand(id, location.Latitude, location.Longitude), cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Queries active nearby drivers within a specified geographic radius.
    /// </summary>
    /// <param name="latitude">Center Latitude (-90 to +90)</param>
    /// <param name="longitude">Center Longitude (-180 to +180)</param>
    /// <param name="radiusKm">Search radius in kilometers (default: 5.0 km)</param>
    /// <param name="cancellationToken">Cancellation Token</param>
    [HttpGet("nearby")]
    [Authorize]
    [ProducesResponseType(typeof(IReadOnlyList<DriverDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<DriverDto>>> GetNearbyDrivers(
        [FromQuery] double latitude,
        [FromQuery] double longitude,
        [FromQuery] double radiusKm = 5.0,
        CancellationToken cancellationToken = default)
    {
        var result = await _mediator.Send(new GetNearbyDriversQuery(latitude, longitude, radiusKm), cancellationToken);
        return Ok(result);
    }
}
