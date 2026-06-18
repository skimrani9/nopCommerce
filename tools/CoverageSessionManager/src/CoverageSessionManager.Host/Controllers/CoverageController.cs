using CoverageSessionManager.Contracts;
using Microsoft.AspNetCore.Mvc;

namespace CoverageSessionManager.Host.Controllers;

[ApiController]
[Route("coverage/tc")]
public sealed class CoverageController : ControllerBase
{
    private readonly ITcWindowClient _tcWindowClient;

    public CoverageController(ITcWindowClient tcWindowClient)
    {
        _tcWindowClient = tcWindowClient;
    }

    [HttpPost("start")]
    public async Task<ActionResult<TcStartResult>> Start([FromBody] TcStartRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var result = await _tcWindowClient.TcStartAsync(request, cancellationToken);
            return Accepted(result);
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(new { error = exception.Message });
        }
        catch (FileNotFoundException exception)
        {
            return StatusCode(500, new { error = exception.Message });
        }
    }

    [HttpPost("end")]
    public async Task<ActionResult<TcEndResult>> End([FromBody] TcEndRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var result = await _tcWindowClient.TcEndAsync(request, cancellationToken);
            return Ok(result);
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(new { error = exception.Message });
        }
        catch (FileNotFoundException exception)
        {
            return StatusCode(500, new { error = exception.Message });
        }
    }
}
