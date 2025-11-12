using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using GestaoChamados.Web.Models;
using GestaoChamados.Web.Services;
using Npgsql;

namespace GestaoChamados.Web.Controllers
{
    // Todas as rotas sob /Usuario/...
    [Authorize(Roles = "usuario")]
    [Route("Usuario")]
    public class UsuarioChamadosController : Controller
    {
        private readonly ChamadoRepository _repoChamados;
        private readonly ChatRepository _chat;
        private readonly IWebHostEnvironment _env;

        public UsuarioChamadosController(
            ChamadoRepository repoChamados,
            ChatRepository chat,
            IWebHostEnvironment env)
        {
            _repoChamados = repoChamados;
            _chat = chat;
            _env = env;
        }

        // GET /Usuario/CriarChamado
        [HttpGet("CriarChamado")]
        public IActionResult CriarChamado()
            => View("~/Views/Usuario/CriarChamado.cshtml", new CriarChamadoViewModel());

        // POST /Usuario/CriarChamado
        [HttpPost("CriarChamado")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CriarChamado(CriarChamadoViewModel vm)
        {
            if (!ModelState.IsValid)
                return View("~/Views/Usuario/CriarChamado.cshtml", vm);

            string? caminhoRelativo = null;

            // Upload opcional de imagem
            if (vm.Anexo is { Length: > 0 })
            {
                // valida tipo
                if (!vm.Anexo.ContentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
                {
                    ModelState.AddModelError(nameof(vm.Anexo), "Anexe apenas imagens.");
                    return View("~/Views/Usuario/CriarChamado.cshtml", vm);
                }
                // valida tamanho (5MB)
                if (vm.Anexo.Length > 5 * 1024 * 1024)
                {
                    ModelState.AddModelError(nameof(vm.Anexo), "Arquivo muito grande (máx. 5MB).");
                    return View("~/Views/Usuario/CriarChamado.cshtml", vm);
                }

                var uploadsDir = Path.Combine(_env.WebRootPath, "uploads");
                Directory.CreateDirectory(uploadsDir);

                var ext = Path.GetExtension(vm.Anexo.FileName);
                var fileName = $"{DateTime.UtcNow:yyyyMMddHHmmssfff}_{Guid.NewGuid():N}{ext}";
                var fullPath = Path.Combine(uploadsDir, fileName);

                await using (var fs = new FileStream(fullPath, FileMode.CreateNew))
                    await vm.Anexo.CopyToAsync(fs);

                caminhoRelativo = $"/uploads/{fileName}";
            }

            // dados do usuário logado
            var usuario = User.Identity?.Name ?? "desconhecido";
            var idUsuario = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? usuario;

            // normaliza "Média"
            var urg = string.Equals(vm.Urgencia, "Média", StringComparison.OrdinalIgnoreCase)
                ? "Média"
                : vm.Urgencia!;

            try
            {
                int id = await _repoChamados.CriarAsync(
                    assunto: vm.Assunto!,
                    descricao: vm.Descricao!,
                    urgencia: urg,
                    situacao: "Aberto", // padrão do módulo do usuário
                    id_usuario: idUsuario,
                    nome: vm.Nome!,
                    email: vm.Email!,
                    usuario: usuario,
                    anexo_caminho: caminhoRelativo
                );

                TempData["Sucesso"] = $"Chamado #{id} criado com sucesso!";
                return RedirectToAction(nameof(MeusChamados));
            }
            catch (Exception ex)
            {
                if (ex is PostgresException pg)
                {
                    var detalhe = $"{pg.SqlState} {pg.MessageText}".Trim();
                    if (!string.IsNullOrWhiteSpace(pg.Detail)) detalhe += $" | Detail: {pg.Detail}";
                    if (!string.IsNullOrWhiteSpace(pg.ConstraintName)) detalhe += $" | Constraint: {pg.ConstraintName}";
                    if (!string.IsNullOrWhiteSpace(pg.ColumnName)) detalhe += $" | Column: {pg.ColumnName}";
                    ModelState.AddModelError(string.Empty, "Erro no banco: " + detalhe);
                }
                else
                {
                    ModelState.AddModelError(string.Empty, "Falha ao salvar o chamado. " + ex.Message);
                }
                return View("~/Views/Usuario/CriarChamado.cshtml", vm);
            }
        }

        // GET /Usuario/MeusChamados?status=Abertos|EmAndamento|Fechados
        [HttpGet("MeusChamados")]
        public async Task<IActionResult> MeusChamados([FromQuery] string? status)
        {
            var idUsuario = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? (User.Identity?.Name ?? "");

            // mapeia filtro textual → situação gravada
            string? filtro = status?.Trim().ToLower() switch
            {
                "abertos" => "Aberto",
                "emandamento" => "Em Andamento",
                "fechados" => "Encerrado",
                _ => null
            };

            var itens = await _repoChamados.ListarPorUsuarioAsync(idUsuario, filtro);
            ViewBag.StatusSelecionado = status ?? "Todos";
            return View("~/Views/Usuario/MeusChamados.cshtml", itens);
        }

        // GET /Usuario/Ver/123
        [HttpGet("Ver/{id:int}")]
        public async Task<IActionResult> Ver(int id)
        {
            var idUsuario = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? (User.Identity?.Name ?? "");
            var chamado = await _repoChamados.ObterAsync(id, idUsuario); // só se for dono
            if (chamado is null)
            {
                TempData["Erro"] = "Chamado não encontrado.";
                return RedirectToAction(nameof(MeusChamados));
            }
            return View("~/Views/Usuario/VerChamado.cshtml", chamado);
        }

        // POST /Usuario/Excluir/123
        [HttpPost("Excluir/{id:int}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Excluir(int id)
        {
            var idUsuario = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? (User.Identity?.Name ?? "");
            try
            {
                var linhas = await _repoChamados.ExcluirAsync(id, idUsuario);
                TempData[linhas > 0 ? "Sucesso" : "Erro"] =
                    linhas > 0 ? $"Chamado #{id} excluído." : "Chamado não encontrado ou sem permissão.";
            }
            catch (PostgresException pg)
            {
                TempData["Erro"] = "Erro no banco: " + pg.MessageText;
            }
            catch (Exception ex)
            {
                TempData["Erro"] = "Falha ao excluir: " + ex.Message;
            }
            return RedirectToAction(nameof(MeusChamados));
        }

        // ===================== CHAT (Usuário) =====================

        // GET /Usuario/Chat/Mensagens?chamadoId=123&desde=2025-01-01T12:34:56Z
        [HttpGet("Chat/Mensagens")]
        public async Task<IActionResult> Mensagens([FromQuery] int chamadoId, [FromQuery] DateTime? desde)
        {
            var idUsuario = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? (User.Identity?.Name ?? "");

            // Garante que o chamado pertence ao usuário
            var dono = await _repoChamados.ObterAsync(chamadoId, idUsuario);
            if (dono is null) return Forbid();

            var msgs = await _chat.ListarAsync(chamadoId, desde, 200);
            return Json(msgs);
        }

        // POST /Usuario/Chat/Enviar
        [HttpPost("Chat/Enviar")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Enviar([FromForm] int chamadoId, [FromForm] string mensagem)
        {
            if (string.IsNullOrWhiteSpace(mensagem))
                return BadRequest("Mensagem vazia.");

            var idUsuario = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? (User.Identity?.Name ?? "");

            // Garante que o chamado pertence ao usuário
            var dono = await _repoChamados.ObterAsync(chamadoId, idUsuario);
            if (dono is null) return Forbid();

            await _chat.EnviarAsync(chamadoId, "usuario", idUsuario, mensagem);
            return Ok();
        }
    }
}
