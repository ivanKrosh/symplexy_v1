using Microsoft.AspNetCore.Mvc;
using Symplexy.Models;
using Symplexy.Services;

namespace Symplexy.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AssistantController : ControllerBase
{
    private readonly OpenAIAssistantService _assistantService;

    public AssistantController(OpenAIAssistantService assistantService)
    {
        _assistantService = assistantService;
    }

    [HttpPost]
    public async Task<IActionResult> Post([FromBody] AssistantRequest request, CancellationToken cancellationToken)
    {
        var response = await _assistantService.SendMessageAsync(request.Message, cancellationToken);
        return Ok(new { response });
    }
}
