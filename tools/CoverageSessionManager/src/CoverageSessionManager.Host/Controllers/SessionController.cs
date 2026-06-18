using CoverageSessionManager.Contracts;
using Microsoft.AspNetCore.Mvc;

namespace CoverageSessionManager.Host.Controllers;

[ApiController]
[Route("sessions")]
public sealed class SessionController : ControllerBase
{
    private readonly ICoverageSessionClient _client;

    public SessionController(ICoverageSessionClient client)
    {
        _client = client;
    }

    [HttpPost]
    public async Task<ActionResult<CoverageSessionDescriptor>> Create(CancellationToken cancellationToken)
    {
        try
        {
            var descriptor = await _client.CreateAsync(null, cancellationToken);
            return Ok(descriptor);
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(new { error = exception.Message });
        }
    }

    [HttpPost("{sessionId}/start")]
    public async Task<IActionResult> Start(string sessionId, CancellationToken cancellationToken)
    {
        try
        {
            await _client.StartAsync(sessionId, cancellationToken);
            return Ok(new { sessionId, status = "Running" });
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(new { error = exception.Message });
        }
        catch (TimeoutException exception)
        {
            return StatusCode(503, new { error = exception.Message });
        }
    }

    [HttpPost("{sessionId}/stop")]
    public async Task<IActionResult> Stop(string sessionId, CancellationToken cancellationToken)
    {
        try
        {
            await _client.StopAsync(sessionId, cancellationToken);
            var validation = await _client.ValidateAsync(sessionId, cancellationToken);
            return Ok(new { sessionId, status = "Stopped", validation });
        }
        catch (InvalidOperationException exception)
        {
            var validation = await _client.ValidateAsync(sessionId, cancellationToken);
            return BadRequest(new { error = exception.Message, validation });
        }
    }

    [HttpGet("{sessionId}/status")]
    public async Task<ActionResult<CoverageSessionStatus>> Status(string sessionId, CancellationToken cancellationToken)
    {
        return Ok(await _client.GetStatusAsync(sessionId, cancellationToken));
    }

    [HttpGet("{sessionId}/validate")]
    public async Task<ActionResult<SessionValidationResult>> Validate(string sessionId, CancellationToken cancellationToken)
    {
        return Ok(await _client.ValidateAsync(sessionId, cancellationToken));
    }
}
