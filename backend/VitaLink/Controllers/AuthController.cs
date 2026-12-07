using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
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

            // Aceita tanto senha em texto puro (caso o seed inicial esteja assim) quanto hash SHA256
            if (gestor == null || (gestor.SenhaHash != senha && gestor.SenhaHash != GerarSha256(senha)))
            {
                ViewBag.Erro = "E-mail ou senha inválidos.";
                return View();
            }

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

            return RedirectToAction("Index", "Home");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Login", "Auth");
        }

        public static string GerarSha256(string texto)
        {
            using var sha = SHA256.Create();
            var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(texto));
            return Convert.ToHexString(bytes).ToLower();
        }
    }
}