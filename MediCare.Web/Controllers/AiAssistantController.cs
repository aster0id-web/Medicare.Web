using MediCare.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers;

[Authorize(Roles = "Patient")]
[Route("AiAssistant")]
public sealed class AiAssistantController : Controller
{
    private readonly IAiAssistantService _aiAssistantService;

    public AiAssistantController(IAiAssistantService aiAssistantService)
    {
        _aiAssistantService = aiAssistantService;
    }

    [HttpPost("Ask")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ask(
        [FromBody] AiChatRequestDto? request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request?.Message))
            return BadRequest(new { error = "Please enter a message." });

        var response = await _aiAssistantService.AskAsync(request.Message.Trim(), cancellationToken);
        return Json(response);
    }
}
