using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VitaLink.Models;

namespace VitaLink.Controllers
{
    public class AuthController : Controller
    {
        private readonly VitaLinkContext _context;

        public AuthController(VitaLinkContext context)
        {
            _context = context;
        }

        // ==========================================
        // ENDPOINTS API (JSON) PARA O FRONT-END
        // ==========================================

        [HttpPost("/api/Auth/login")]
        public async Task<IActionResult> LoginApi([FromBody] LoginRequest request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Senha))
            {
                return BadRequest("Preencha o e-mail e a senha.");
            }

            var gestor = await _context.Gestors
                .Include(g => g.IdUniPresenteNavigation)
                .FirstOrDefaultAsync(g => g.Email == request.Email.Trim());

            if (gestor == null || (gestor.SenhaHash != request.Senha && gestor.SenhaHash != GerarSha256(request.Senha)))
            {
                return Unauthorized("E-mail ou senha inválidos.");
            }

            await AutenticarSessaoAsync(gestor);

            return Ok(new
            {
                id = gestor.IdGestor,
                nome = gestor.NomeGestor,
                email = gestor.Email,
                perfil = gestor.Perfil,
                idUnidade = gestor.IdUniPresente,
                nomeUnidade = gestor.IdUniPresenteNavigation?.NomeUnidade ?? "Unidade"
            });
        }

        [HttpPost("/api/Auth/logout")]
        public async Task<IActionResult> LogoutApi()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return Ok(new { mensagem = "Sessão encerrada." });
        }

        [Authorize]
        [HttpGet("/api/Auth/me")]
        public IActionResult Me()
        {
            return Ok(new
            {
                id = User.FindFirstValue(ClaimTypes.NameIdentifier),
                nome = User.Identity?.Name,
                email = User.FindFirstValue(ClaimTypes.Email),
                perfil = User.FindFirstValue(ClaimTypes.Role),
                idUnidade = User.FindFirstValue("IdUnidade"),
                nomeUnidade = User.FindFirstValue("NomeUnidade")
            });
        }

        // ==========================================
        // ROTAS MVC ORIGINAIS
        // ==========================================

        [HttpGet]
        public IActionResult Login()
        {
            if (User.Identity != null && User.Identity.IsAuthenticated)
            {
                return RedirectToAction("Index", "Home");
            }
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(string email, string senha)
        {
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(senha))
            {
                ViewBag.Erro = "Preencha o e-mail e a senha.";
                return View();
            }

            var gestor = await _context.Gestors
                .Include(g => g.IdUniPresenteNavigation)
                .FirstOrDefaultAsync(g => g.Email == email.Trim());

            if (gestor == null || (gestor.SenhaHash != senha && gestor.SenhaHash != GerarSha256(senha)))
            {
                ViewBag.Erro = "E-mail ou senha inválidos.";
                return View();
            }

            await AutenticarSessaoAsync(gestor);
            return RedirectToAction("Index", "Home");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Login", "Auth");
        }

        private async Task AutenticarSessaoAsync(Gestor gestor)
        {
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, gestor.IdGestor.ToString()),
                new Claim(ClaimTypes.Name, gestor.NomeGestor),
                new Claim(ClaimTypes.Email, gestor.Email),
                new Claim(ClaimTypes.Role, gestor.Perfil),
                new Claim("IdUnidade", gestor.IdUniPresente.ToString()),
                new Claim("NomeUnidade", gestor.IdUniPresenteNavigation?.NomeUnidade ?? "Unidade")
            };

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(identity));
        }

        public static string GerarSha256(string texto)
        {
            using var sha = SHA256.Create();
            var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(texto));
            return Convert.ToHexString(bytes).ToLower();
        }
    }

    public class LoginRequest
    {
        public string Email { get; set; }
        public string Senha { get; set; }
    }
}