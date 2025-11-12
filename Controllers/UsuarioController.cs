using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GestaoChamados.Web.Controllers
{
    [Authorize(Roles = "usuario")]
    public class UsuarioController : Controller
    {
        [HttpGet]
        public IActionResult Index() => View();            // MENU

        [HttpGet]
        public IActionResult Ajuda() => View();            // AJUDA.AI

        [HttpGet]
        public IActionResult CriarChamado() => View();     // CRIAR CHAMADO

        [HttpGet]
        public IActionResult MeusChamados() => View();     // MEUS CHAMADOS
    }
}
