using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using GestaoChamados.Web.Services;
using System.Security.Claims;

namespace GestaoChamados.Web.Controllers
{
    [Authorize(Roles = "funcionario")]
    [Route("Funcionario")]
    public class FuncionarioChamadosController : Controller
    {
        private readonly FuncionarioChamadoRepository _repo;
        private readonly ChatRepository _chat;

        public FuncionarioChamadosController(FuncionarioChamadoRepository repo, ChatRepository chat)
        {
            _repo = repo;
            _chat = chat;
        }

        [HttpGet("")]
        public IActionResult Index() => View("~/Views/Funcionario/Index.cshtml");


        [HttpGet("ChamadosEmAberto")]
        public async Task<IActionResult> ChamadosEmAberto()
        {
            var itens = await _repo.ListarTodosPorSituacaoAsync("Aberto");
            ViewBag.Titulo = "Chamados em Aberto";
            return View("~/Views/Funcionario/Lista.cshtml", itens);
        }

        [HttpGet("ChamadosEmAndamento")]
        public async Task<IActionResult> ChamadosEmAndamento()
        {
            var itens = await _repo.ListarTodosPorSituacaoAsync("Em Andamento");
            ViewBag.Titulo = "Chamados em Andamento";
            return View("~/Views/Funcionario/Lista.cshtml", itens);
        }

        [HttpGet("ChamadosEncerrados")]
        public async Task<IActionResult> ChamadosEncerrados()
        {
            var itens = await _repo.ListarTodosPorSituacaoAsync("Encerrado");
            ViewBag.Titulo = "Chamados Encerrados";
            return View("~/Views/Funcionario/Lista.cshtml", itens);
        }

        [HttpGet("Ver/{id:int}")]
        public async Task<IActionResult> Ver(int id)
        {
            var c = await _repo.ObterByIdAsync(id);
            if (c is null)
            {
                TempData["Erro"] = "Chamado não encontrado.";
                return RedirectToAction(nameof(ChamadosEmAberto));
            }
            return View("~/Views/Funcionario/VerChamado.cshtml", c);
        }

        [HttpPost("Abrir/{id:int}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Abrir(int id)
        {
            await _repo.AtualizarSituacaoAsync(id, "Em Andamento");
            TempData["Sucesso"] = $"Chamado #{id} aberto (em andamento).";
            return RedirectToAction(nameof(Ver), new { id });
        }

        [HttpPost("Finalizar/{id:int}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Finalizar(int id)
        {
            await _repo.AtualizarSituacaoAsync(id, "Encerrado");
            TempData["Sucesso"] = $"Chamado #{id} finalizado.";
            return RedirectToAction(nameof(Ver), new { id });
        }

        [HttpGet("Chat/Mensagens")]
        public async Task<IActionResult> Mensagens([FromQuery] int chamadoId, [FromQuery] DateTime? desde)
        {
            var msgs = await _chat.ListarAsync(chamadoId, desde, 200);
            return Json(msgs);
        }

        // POST /Chat/Enviar
        [HttpPost("Chat/Enviar")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Enviar([FromForm] int chamadoId, [FromForm] string mensagem)
        {
            if (string.IsNullOrWhiteSpace(mensagem))
                return BadRequest("Mensagem vazia.");

            var userId = User.Identity?.Name ?? "user";

            await _chat.EnviarAsync(chamadoId, "usuario", userId, mensagem);

            // Detecta se é requisição AJAX
            var isAjax = string.Equals(
                Request.Headers["X-Requested-With"],
                "XMLHttpRequest",
                StringComparison.OrdinalIgnoreCase
            );

            if (isAjax)
                return Ok(new { ok = true });

            return RedirectToAction("Ver", new { id = chamadoId });
        }
    }
}
