using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

[Authorize(Roles = "admin")]
public class AdminController : Controller
{
    public IActionResult Index() => View();
}

[Authorize(Roles = "funcionario")]
public class FuncionarioController : Controller
{
    public IActionResult Index() => View();
}

[Authorize(Roles = "usuario")]
public class UsuarioController : Controller
{
    public IActionResult Index() => View();
}
