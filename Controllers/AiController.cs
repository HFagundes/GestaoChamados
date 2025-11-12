using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using GestaoChamados.Web.Services;

namespace GestaoChamados.Web.Controllers
{
    [ApiController]
    [Route("api/ai")]
    [IgnoreAntiforgeryToken]
    [Authorize]
    public class AiController : Controller
    {
        private readonly OllamaAiService _ai;
        public AiController(OllamaAiService ai) => _ai = ai;

        public record AskDto(string question, List<ChatMessage>? history);

        [HttpPost("chat")]
        public async Task<IActionResult> Chat([FromBody] AskDto dto, CancellationToken ct)
        {
            var answer = await _ai.PerguntarAsync(dto.question, dto.history ?? new(), ct);
            return Ok(new { answer });
        }

        [HttpPost("chat-stream")]
        public async Task ChatStream([FromBody] AskDto dto, CancellationToken ct)
        {
            Response.Headers.ContentType = "text/event-stream";
            await foreach (var chunk in _ai.PerguntarStreamAsync(dto.question, dto.history ?? new(), ct))
            {
                await Response.WriteAsync($"data: {chunk}\n\n", ct);
                await Response.Body.FlushAsync(ct);
            }
        }
    }
}
