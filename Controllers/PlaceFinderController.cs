using MediatR;
using Microsoft.AspNetCore.Mvc;
using Symplexy.Commands;

namespace Symplexy.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PlaceFinderController : ControllerBase
{
    private readonly IMediator _mediator;

    public PlaceFinderController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpPost]
    public async Task<IActionResult> Post([FromBody] FindPlaceCommand command, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(command, cancellationToken);
        return Ok(result);
    }
}
