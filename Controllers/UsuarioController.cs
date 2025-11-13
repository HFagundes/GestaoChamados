using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GestaoChamados.Web.Controllers
{
    [Authorize(Roles = "usuario")]
    public class UsuarioController : Controller
    {
        [HttpGet]
        public IActionResult Index() => View();          

        [HttpGet]
        public IActionResult Ajuda() => View();            

        [HttpGet]
        public IActionResult CriarChamado() => View();    

        [HttpGet]
        public IActionResult MeusChamados() => View();     
    }
}
