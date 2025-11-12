using System.Security.Claims;
using GestaoChamados.Web.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

[AllowAnonymous]
public class LoginController : Controller
{
    private readonly UserRepository _repo;
    public LoginController(UserRepository repo) => _repo = repo;

    [HttpGet]
    public IActionResult Index(string? returnUrl = null)
        => View(new LoginViewModel { ReturnUrl = returnUrl });

    [HttpPost]
    public async Task<IActionResult> Index(LoginViewModel vm)
    {
        if (string.IsNullOrWhiteSpace(vm.Usuario) || string.IsNullOrWhiteSpace(vm.Senha))
        {
            vm.Erro = "Informe usuário e senha.";
            return View(vm);
        }

        var user = await _repo.AutenticarAsync(vm.Usuario.Trim(), vm.Senha);
        if (user is null)
        {
            vm.Erro = "Usuário ou senha inválidos.";
            return View(vm);
        }

        // Claims + Role = tipo (admin|funcionario|usuario)
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.Name, user.Usuario),
            new Claim(ClaimTypes.Role, user.Tipo)
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identity);

        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal,
            new AuthenticationProperties { IsPersistent = vm.LembrarMe });

        // redireciona por tipo
        return user.Tipo switch
        {
            "admin" => RedirectToAction("Index", "Admin"),
            "funcionario" => RedirectToAction("Index", "Funcionario"),
            "usuario" => RedirectToAction("Index", "Usuario"),
            _ => Redirect(vm.ReturnUrl ?? Url.Action("Index", "Usuario")!)
        };
    }

    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(Index));
    }
}
