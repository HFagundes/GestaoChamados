using System.Security.Claims;
using System.Net.Http.Headers;
using System.Threading.Tasks;
using Dapper;
using Npgsql;
using Microsoft.AspNetCore.Authentication.Cookies;
using GestaoChamados.Web.Services;
using GestaoChamados.Web.Helpers;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();

builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(opt =>
    {
        opt.LoginPath = "/Login";
        opt.LogoutPath = "/Login/Logout";
        opt.ExpireTimeSpan = TimeSpan.FromDays(14);
        opt.SlidingExpiration = true;
    });

builder.Services.AddAuthorization();

builder.Services.AddHttpContextAccessor();

var connStr = builder.Configuration.GetConnectionString("Default")!;

builder.Services.AddSingleton<ChamadoRepository>(
    _ => new ChamadoRepository(connStr)
);

builder.Services.AddSingleton<ChatRepository>(
    _ => new ChatRepository(connStr)
);

builder.Services.AddSingleton<UserRepository>(
    _ => new UserRepository(connStr)
);

builder.Services.AddSingleton<FuncionarioChamadoRepository>(
    _ => new FuncionarioChamadoRepository(connStr)
);

builder.Services.AddScoped<FuncionarioLayoutHelper>();
builder.Services.AddScoped<UsuarioLayoutHelper>();

builder.Services.AddHttpClient<OllamaClient>((sp, http) =>
{
    var cfg = sp.GetRequiredService<IConfiguration>().GetSection("Ollama");
    http.BaseAddress = new Uri(cfg["BaseUrl"]!);
    http.Timeout = TimeSpan.FromMinutes(5);
    http.DefaultRequestHeaders.Accept.Add(
        new MediaTypeWithQualityHeaderValue("application/json"));
});

builder.Services.AddScoped<OllamaAiService>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Login}/{action=Index}/{id?}");

app.Run();

public record UsuarioDb(string Usuario, string Senha, string Tipo);

public class UserRepository
{
    private readonly string _connStr;

    public UserRepository(string connStr) => _connStr = connStr;

    public async Task<UsuarioDb?> AutenticarAsync(string usuario, string senha)
    {
        const string sql = """
            SELECT usuario, senha, tipo
            FROM usuarios
            WHERE usuario = @usuario AND senha = @senha
            LIMIT 1;
            """;

        await using var conn = new NpgsqlConnection(_connStr);
        return await conn.QueryFirstOrDefaultAsync<UsuarioDb>(sql, new { usuario, senha });
    }
}
