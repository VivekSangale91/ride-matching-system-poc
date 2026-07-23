using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RideMatching.Application.DTOs;
using RideMatching.Application.Features.Rides;

namespace RideMatching.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Produces("application/json")]
public class RidesController : ControllerBase
{
    private readonly ISender _mediator;

    public RidesController(ISender mediator)
    {
        _mediator = mediator;
    }

    /// <summary>
    /// Creates a new ride request for a rider and triggers real-time driver matching.
    /// </summary>
    /// <param name="command">Pickup and Dropoff geographic coordinates</param>
    /// <param name="cancellationToken">Cancellation Token</param>
    [HttpPost]
    [Authorize]
    [ProducesResponseType(typeof(RideRequestDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RideRequestDto>> CreateRide([FromBody] CreateRideRequestCommand command, CancellationToken cancellationToken)
    {
        if (User?.Identity?.IsAuthenticated == true && !User.IsInRole("Admin"))
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!string.Equals(userId, command.RiderId.ToString(), StringComparison.OrdinalIgnoreCase))
            {
                return Forbid();
            }
        }

        var result = await _mediator.Send(command, cancellationToken);
        return CreatedAtAction(nameof(GetRideById), new { id = result.Id }, result);
    }

    /// <summary>
    /// Checks ride status, assigned driver details, and current trip progress.
    /// </summary>
    /// <param name="id">Ride Request unique Identifier</param>
    /// <param name="cancellationToken">Cancellation Token</param>
    [HttpGet("{id:guid}")]
    [Authorize]
    [ProducesResponseType(typeof(RideRequestDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RideRequestDto>> GetRideById(Guid id, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new GetRideByIdQuery(id), cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Action for driver to accept an assigned ride offer.
    /// </summary>
    /// <param name="id">Ride Request unique Identifier</param>
    /// <param name="dto">Accept ride request payload containing Driver ID</param>
    /// <param name="cancellationToken">Cancellation Token</param>
    [HttpPatch("{id:guid}/accept")]
    [Authorize]
    [ProducesResponseType(typeof(RideRequestDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<RideRequestDto>> AcceptRide(Guid id, [FromBody] AcceptRideRequestDto dto, CancellationToken cancellationToken)
    {
        if (User?.Identity?.IsAuthenticated == true && !User.IsInRole("Admin"))
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!string.Equals(userId, dto.DriverId.ToString(), StringComparison.OrdinalIgnoreCase))
            {
                return Forbid();
            }
        }

        var result = await _mediator.Send(new AcceptRideCommand(id, dto.DriverId), cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Action for driver to complete an active trip upon reaching destination.
    /// </summary>
    /// <param name="id">Ride Request unique Identifier</param>
    /// <param name="dto">Complete ride request payload containing Driver ID and optional final fare</param>
    /// <param name="cancellationToken">Cancellation Token</param>
    [HttpPatch("{id:guid}/complete")]
    [Authorize]
    [ProducesResponseType(typeof(RideRequestDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<RideRequestDto>> CompleteRide(Guid id, [FromBody] CompleteRideRequestDto dto, CancellationToken cancellationToken)
    {
        if (User?.Identity?.IsAuthenticated == true && !User.IsInRole("Admin"))
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!string.Equals(userId, dto.DriverId.ToString(), StringComparison.OrdinalIgnoreCase))
            {
                return Forbid();
            }
        }

        var result = await _mediator.Send(new CompleteRideCommand(id, dto.DriverId, dto.FinalFare), cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Cancels a ride request.
    /// </summary>
    /// <param name="id">Ride Request unique Identifier</param>
    /// <param name="dto">Cancel ride request payload containing reason</param>
    /// <param name="cancellationToken">Cancellation Token</param>
    [HttpPatch("{id:guid}/cancel")]
    [Authorize]
    [ProducesResponseType(typeof(RideRequestDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<RideRequestDto>> CancelRide(Guid id, [FromBody] CancelRideRequestDto dto, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new CancelRideCommand(id, dto.Reason), cancellationToken);
        return Ok(result);
    }
}
