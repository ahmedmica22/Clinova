using Clinova.Application.DTOs;
using Clinova.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Clinova.Presentation.Controllers;

[ApiController]
[Route("api/patient/assistant")]
[Authorize(Policy = "PatientApi")]
[TypeFilter(typeof(ApiExceptionFilter))]
public sealed class PatientAssistantController(AssistantService assistant, ConversationService conversations)
    : ControllerBase
{
    [EnableRateLimiting("Assistant")]
    [HttpPost("messages")]
    public Task<AssistantReply> Ask(AskInput input, CancellationToken ct) => assistant.AskAsync(User, input, ct);

    [HttpGet("conversations")]
    public Task<IReadOnlyList<ConversationView>> List(CancellationToken ct) => conversations.ListAsync(User, ct);

    [HttpGet("conversations/{id:int}")]
    public Task<IReadOnlyList<ChatMessageView>> Messages(int id, CancellationToken ct) =>
        conversations.MessagesAsync(User, id, ct);

    [HttpDelete("conversations/{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await conversations.DeleteAsync(User, id, ct);
        return NoContent();
    }
}
