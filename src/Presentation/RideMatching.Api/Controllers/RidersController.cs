using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RideMatching.Application.DTOs;
using RideMatching.Application.Features.Riders;

namespace RideMatching.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Produces("application/json")]
public class RidersController : ControllerBase
{
    private readonly ISender _mediator;

    public RidersController(ISender mediator)
    {
        _mediator = mediator;
    }

    /// <summary>
    /// Registers a new rider profile.
    /// </summary>
    /// <param name="command">Rider profile creation details</param>
    /// <param name="cancellationToken">Cancellation Token</param>
    [HttpPost]
    [AllowAnonymous]
    [ProducesResponseType(typeof(RiderDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<RiderDto>> RegisterRider([FromBody] RegisterRiderCommand command, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(command, cancellationToken);
        return CreatedAtAction(nameof(GetRiderById), new { id = result.Id }, result);
    }

    /// <summary>
    /// Retrieves rider details by unique ID.
    /// </summary>
    /// <param name="id">Rider unique Identifier</param>
    /// <param name="cancellationToken">Cancellation Token</param>
    [HttpGet("{id:guid}")]
    [Authorize]
    [ProducesResponseType(typeof(RiderDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RiderDto>> GetRiderById(Guid id, CancellationToken cancellationToken)
    {
        if (User?.Identity?.IsAuthenticated == true && !User.IsInRole("Admin"))
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!string.Equals(userId, id.ToString(), StringComparison.OrdinalIgnoreCase))
            {
                return Forbid();
            }
        }

        var result = await _mediator.Send(new GetRiderByIdQuery(id), cancellationToken);
        return Ok(result);
    }
}
