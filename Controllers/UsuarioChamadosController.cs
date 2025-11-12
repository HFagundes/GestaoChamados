using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using GestaoChamados.Web.Models;
using GestaoChamados.Web.Services;
using Npgsql;

namespace GestaoChamados.Web.Controllers
{
    [Authorize(Roles = "usuario")]
    [Route("Usuario")]
    public class UsuarioChamadosController : Controller
    {
        private readonly ChamadoRepository _repo;
        private readonly ChatRepository _chat;
        private readonly IWebHostEnvironment _env;

        public UsuarioChamadosController(ChamadoRepository repo, ChatRepository chat, IWebHostEnvironment env)
        {
            _repo = repo;
            _chat = chat;
            _env = env;
        }

        // ====== PÁGINAS PRINCIPAIS ======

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

            if (vm.Anexo is { Length: > 0 })
            {
                if (!vm.Anexo.ContentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
                {
                    ModelState.AddModelError(nameof(vm.Anexo), "Anexe apenas imagens.");
                    return View("~/Views/Usuario/CriarChamado.cshtml", vm);
                }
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

            var usuario = User.Identity?.Name ?? "desconhecido";
            var idUsuario = usuario;
            var urg = string.Equals(vm.Urgencia, "Média", StringComparison.OrdinalIgnoreCase) ? "Média" : vm.Urgencia!;

            try
            {
                int id = await _repo.CriarAsync(
                    assunto: vm.Assunto!,
                    descricao: vm.Descricao!,
                    urgencia: urg,
                    situacao: "Aberto",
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
            var idUsuario = User.Identity?.Name ?? "";

            string? filtro = status?.Trim().ToLower() switch
            {
                "abertos" => "Aberto",
                "emandamento" => "Em Andamento",
                "fechados" => "Encerrado",
                _ => null
            };

            var itens = await _repo.ListarPorUsuarioAsync(idUsuario, filtro);
            ViewBag.StatusSelecionado = status ?? "Todos";
            return View("~/Views/Usuario/MeusChamados.cshtml", itens);
        }

        // GET /Usuario/Ver/{id}
        [HttpGet("Ver/{id:int}")]
        public async Task<IActionResult> Ver(int id)
        {
            var idUsuario = User.Identity?.Name ?? "";
            var c = await _repo.ObterAsync(id, idUsuario); // mantém segurança na tela de VER
            if (c is null)
            {
                TempData["Erro"] = "Chamado não encontrado.";
                return RedirectToAction(nameof(MeusChamados));
            }
            return View("~/Views/Usuario/VerChamado.cshtml", c);
        }

        // POST /Usuario/Excluir/{id}
        [HttpPost("Excluir/{id:int}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Excluir(int id)
        {
            var idUsuario = User.Identity?.Name ?? "";
            try
            {
                var linhas = await _repo.ExcluirAsync(id, idUsuario);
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


        [HttpGet("Chat/Mensagens")]
        public async Task<IActionResult> Mensagens([FromQuery] int chamadoId, [FromQuery] DateTime? desde)
        {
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

            var userId = User.Identity?.Name ?? "usuario";
            var id = await _chat.EnviarAsync(chamadoId, "usuario", userId, mensagem);

            // Se o JS não interceptar (submit normal), redireciona de volta
            var isAjax = string.Equals(Request.Headers["X-Requested-With"], "XMLHttpRequest",
                                       StringComparison.OrdinalIgnoreCase);
            if (!isAjax)
                return RedirectToAction("Ver", new { id = chamadoId });

            return Ok(new { ok = true, id });
        }

    }
}
