using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VitaLink.Models;

namespace VitaLink.Controllers.Api
{
    [ApiController]
    [Route("api/auth")]
    public class AuthApiController : ControllerBase
    {
        private readonly VitaLinkContext _context;

        public AuthApiController(VitaLinkContext context)
        {
            _context = context;
        }

        public record LoginRequest(string Email, string Senha);

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Senha))
                return BadRequest(new { mensagem = "E-mail e senha são obrigatórios." });

            var gestor = await _context.Gestors
                .Include(g => g.IdUniPresenteNavigation)
                .FirstOrDefaultAsync(g => g.Email == request.Email.Trim());

            if (gestor == null || (gestor.SenhaHash != request.Senha && gestor.SenhaHash != GerarSha256(request.Senha)))
                return Unauthorized(new { mensagem = "E-mail ou senha inválidos." });

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, gestor.IdGestor.ToString()),
                new Claim(ClaimTypes.Name, gestor.NomeGestor),
                new Claim(ClaimTypes.Email, gestor.Email),
                new Claim(ClaimTypes.Role, gestor.Perfil),
                new Claim("IdUnidade", gestor.IdUniPresente.ToString()),
                new Claim("NomeUnidade", gestor.IdUniPresenteNavigation?.NomeUnidade ?? "")
            };

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));

            return Ok(new
            {
                gestor.IdGestor,
                gestor.NomeGestor,
                gestor.Email,
                gestor.Perfil,
                gestor.IdUniPresente,
                NomeUnidade = gestor.IdUniPresenteNavigation?.NomeUnidade,
                TipoUnidade = gestor.IdUniPresenteNavigation?.Tipo
            });
        }

        [Authorize]
        [HttpGet("me")]
        public IActionResult Me()
        {
            return Ok(new
            {
                IdGestor = User.FindFirstValue(ClaimTypes.NameIdentifier),
                NomeGestor = User.Identity?.Name,
                Email = User.FindFirstValue(ClaimTypes.Email),
                Perfil = User.FindFirstValue(ClaimTypes.Role),
                IdUnidade = User.FindFirstValue("IdUnidade"),
                NomeUnidade = User.FindFirstValue("NomeUnidade")
            });
        }

        [HttpPost("logout")]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return Ok(new { mensagem = "Sessão encerrada." });
        }

        private static string GerarSha256(string texto)
        {
            using var sha = SHA256.Create();
            var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(texto));
            return Convert.ToHexString(bytes).ToLower();
        }
    }
}