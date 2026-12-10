using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VitaLink.Models;

namespace VitaLink.Controllers
{
    [Authorize]
    public class GestorController : Controller
    {
        private readonly VitaLinkContext _context;

        public GestorController(VitaLinkContext context)
        {
            _context = context;
        }

        // ==========================================
        // ENDPOINTS API (JSON) PARA O FRONT-END
        // ==========================================

        [HttpGet("/api/Gestor")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> ListarApi()
        {
            var gestores = await _context.Gestors
                .Include(g => g.IdUniPresenteNavigation)
                .OrderBy(g => g.NomeGestor)
                .Select(g => new
                {
                    idGestor = g.IdGestor,
                    nomeGestor = g.NomeGestor,
                    email = g.Email,
                    perfil = g.Perfil,
                    idUnidade = g.IdUniPresente,
                    nomeUnidade = g.IdUniPresenteNavigation != null
                        ? g.IdUniPresenteNavigation.NomeUnidade
                        : "Não vinculada"
                })
                .ToListAsync();

            return Ok(gestores);
        }

        [HttpPost("/api/Gestor")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> CriarApi([FromBody] NovoGestorRequest request)
        {
            if (request == null ||
                string.IsNullOrWhiteSpace(request.NomeGestor) ||
                string.IsNullOrWhiteSpace(request.Email) ||
                string.IsNullOrWhiteSpace(request.Senha) ||
                string.IsNullOrWhiteSpace(request.Perfil) ||
                request.IdUnidade <= 0)
            {
                return BadRequest("Preencha todos os campos obrigatórios (nome, e-mail, senha, perfil e unidade).");
            }

            string perfilNorm = request.Perfil.Trim();
            if (perfilNorm != "MedicoUPA" && perfilNorm != "GestorHospital" && perfilNorm != "Admin")
            {
                return BadRequest("Perfil inválido. Use MedicoUPA, GestorHospital ou Admin.");
            }

            string emailNorm = request.Email.Trim().ToLowerInvariant();
            bool emailJaExiste = await _context.Gestors.AnyAsync(g => g.Email.ToLower() == emailNorm);
            if (emailJaExiste)
            {
                return BadRequest("Já existe um usuário cadastrado com este e-mail.");
            }

            var novoGestor = new Gestor
            {
                IdUniPresente = request.IdUnidade,
                NomeGestor = request.NomeGestor.Trim(),
                Email = emailNorm,
                SenhaHash = AuthController.GerarSha256(request.Senha.Trim()),
                Perfil = perfilNorm
            };

            try
            {
                _context.Gestors.Add(novoGestor);
                await _context.SaveChangesAsync();

                return Ok(new
                {
                    idGestor = novoGestor.IdGestor,
                    nomeGestor = novoGestor.NomeGestor,
                    email = novoGestor.Email,
                    perfil = novoGestor.Perfil,
                    idUnidade = novoGestor.IdUniPresente
                });
            }
            catch (DbUpdateException)
            {
                return StatusCode(500, "Não foi possível salvar o gestor no banco de dados.");
            }
        }

        [HttpPut("/api/Gestor/{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> AtualizarApi(int id, [FromBody] NovoGestorRequest request)
        {
            if (request == null)
                return BadRequest("Nenhum dado foi enviado.");

            var gestor = await _context.Gestors.FindAsync(id);
            if (gestor == null)
                return NotFound("Gestor não encontrado.");

            string nome = request.NomeGestor?.Trim();
            string email = request.Email?.Trim().ToLowerInvariant();
            string senha = request.Senha?.Trim();
            string perfil = request.Perfil?.Trim();
            int idUnidade = request.IdUnidade;

            if (string.IsNullOrWhiteSpace(nome) ||
                string.IsNullOrWhiteSpace(email) ||
                string.IsNullOrWhiteSpace(perfil) ||
                idUnidade <= 0)
            {
                return BadRequest("Nome, e-mail, perfil e unidade são obrigatórios.");
            }

            if (perfil != "MedicoUPA" && perfil != "GestorHospital" && perfil != "Admin")
            {
                return BadRequest("Perfil inválido.");
            }

            bool emailEmUso = await _context.Gestors.AnyAsync(g => g.Email.ToLower() == email && g.IdGestor != id);
            if (emailEmUso)
            {
                return BadRequest("Já existe outro gestor cadastrado com este e-mail.");
            }

            gestor.NomeGestor = nome;
            gestor.Email = email;
            gestor.Perfil = perfil;
            gestor.IdUniPresente = idUnidade;

            // Só altera a senha se o Admin digitar uma nova no modal
            if (!string.IsNullOrWhiteSpace(senha))
            {
                gestor.SenhaHash = AuthController.GerarSha256(senha);
            }

            try
            {
                await _context.SaveChangesAsync();
                return Ok(new { mensagem = "Gestor atualizado com sucesso." });
            }
            catch (DbUpdateException)
            {
                return StatusCode(500, "Erro ao atualizar os dados do gestor no banco.");
            }
        }

        [HttpDelete("/api/Gestor/{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> ExcluirApi(int id)
        {
            var gestor = await _context.Gestors.FindAsync(id);
            if (gestor == null)
            {
                return NotFound("Gestor não encontrado.");
            }

            try
            {
                _context.Gestors.Remove(gestor);
                await _context.SaveChangesAsync();
                return Ok(new { mensagem = "Gestor excluído com sucesso." });
            }
            catch (DbUpdateException)
            {
                return BadRequest("Não é possível excluir este gestor porque existem registros de histórico vinculados a ele.");
            }
        }

        public async Task<IActionResult> Index()
        {
            var vitaLinkContext = _context.Gestors.Include(g => g.IdUniPresenteNavigation);
            return View(await vitaLinkContext.ToListAsync());
        }

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null || _context.Gestors == null)
            {
                return NotFound();
            }

            var gestor = await _context.Gestors
                .Include(g => g.IdUniPresenteNavigation)
                .FirstOrDefaultAsync(m => m.IdGestor == id);

            if (gestor == null)
            {
                return NotFound();
            }

            return View(gestor);
        }

        public IActionResult Create()
        {
            ViewData["IdUniPresente"] = new SelectList(_context.UnidadeSaudes, "IdUnidade", "NomeUnidade");
            return View();
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdGestor,IdUniPresente,NomeGestor,Email,SenhaHash,Perfil")] Gestor gestor)
        {
            ModelState.Remove("IdUniPresenteNavigation");

            if (ModelState.IsValid)
            {
                try
                {
                    gestor.SenhaHash = AuthController.GerarSha256(gestor.SenhaHash);
                    _context.Add(gestor);
                    await _context.SaveChangesAsync();
                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateException)
                {
                    ModelState.AddModelError(string.Empty, "Não foi possível salvar o gestor. Verifique se o e-mail já existe ou se o perfil é válido.");
                }
            }

            ViewData["IdUniPresente"] = new SelectList(_context.UnidadeSaudes, "IdUnidade", "NomeUnidade", gestor.IdUniPresente);
            return View(gestor);
        }

        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null || _context.Gestors == null)
            {
                return NotFound();
            }

            var gestor = await _context.Gestors.FindAsync(id);
            if (gestor == null)
            {
                return NotFound();
            }

            ViewData["IdUniPresente"] = new SelectList(_context.UnidadeSaudes, "IdUnidade", "NomeUnidade", gestor.IdUniPresente);
            return View(gestor);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("IdGestor,IdUniPresente,NomeGestor,Email,SenhaHash,Perfil")] Gestor gestor)
        {
            if (id != gestor.IdGestor)
            {
                return NotFound();
            }

            ModelState.Remove("IdUniPresenteNavigation");

            if (ModelState.IsValid)
            {
                try
                {
                    var senhaAtual = await _context.Gestors
                        .Where(g => g.IdGestor == id)
                        .Select(g => g.SenhaHash)
                        .FirstOrDefaultAsync();

                    if (!string.IsNullOrEmpty(gestor.SenhaHash) && gestor.SenhaHash != senhaAtual)
                    {
                        gestor.SenhaHash = AuthController.GerarSha256(gestor.SenhaHash);
                    }

                    _context.Update(gestor);
                    await _context.SaveChangesAsync();
                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!GestorExists(gestor.IdGestor))
                    {
                        return NotFound();
                    }
                    throw;
                }
                catch (DbUpdateException)
                {
                    ModelState.AddModelError(string.Empty, "Não foi possível atualizar o gestor. Verifique os dados informados.");
                }
            }

            ViewData["IdUniPresente"] = new SelectList(_context.UnidadeSaudes, "IdUnidade", "NomeUnidade", gestor.IdUniPresente);
            return View(gestor);
        }

        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null || _context.Gestors == null)
            {
                return NotFound();
            }

            var gestor = await _context.Gestors
                .Include(g => g.IdUniPresenteNavigation)
                .FirstOrDefaultAsync(m => m.IdGestor == id);

            if (gestor == null)
            {
                return NotFound();
            }

            return View(gestor);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            if (_context.Gestors == null)
            {
                return Problem("Entity set 'VitaLinkContext.Gestors' is null.");
            }

            var gestor = await _context.Gestors
                .Include(g => g.IdUniPresenteNavigation)
                .FirstOrDefaultAsync(g => g.IdGestor == id);

            if (gestor == null)
            {
                return RedirectToAction(nameof(Index));
            }

            try
            {
                _context.Gestors.Remove(gestor);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateException)
            {
                ViewBag.Erro = "Não é possível excluir este gestor porque existem registros de histórico ou transferências vinculados a ele.";
                return View("Delete", gestor);
            }
        }

        private bool GestorExists(int id)
        {
            return (_context.Gestors?.Any(e => e.IdGestor == id)).GetValueOrDefault();
        }
    }

    public class NovoGestorRequest
    {
        public string NomeGestor { get; set; }
        public string Email { get; set; }
        public string Senha { get; set; }
        public string Perfil { get; set; }
        public int IdUnidade { get; set; }
    }
}