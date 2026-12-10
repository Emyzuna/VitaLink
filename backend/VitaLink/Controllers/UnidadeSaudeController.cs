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
    public class UnidadeSaudeController : Controller
    {
        private readonly VitaLinkContext _context;

        public UnidadeSaudeController(VitaLinkContext context)
        {
            _context = context;
        }

     
        [HttpGet("/api/UnidadeSaude")]
        public async Task<IActionResult> ListarApi([FromQuery] string tipo = null, [FromQuery] string busca = null)
        {
            var query = _context.UnidadeSaudes.AsQueryable();

            if (!string.IsNullOrWhiteSpace(tipo) && !tipo.Equals("TODOS", StringComparison.OrdinalIgnoreCase))
            {
                string tipoNorm = tipo.Trim().ToUpperInvariant();
                query = query.Where(u => u.Tipo == tipoNorm);
            }

            if (!string.IsNullOrWhiteSpace(busca))
            {
                string termo = busca.Trim().ToLower();
                query = query.Where(u =>
                    u.NomeUnidade.ToLower().Contains(termo) ||
                    (u.Cidade != null && u.Cidade.ToLower().Contains(termo)));
            }

            var unidades = await query
                .OrderBy(u => u.Tipo)
                .ThenBy(u => u.NomeUnidade)
                .Select(u => new
                {
                    idUnidade = u.IdUnidade,
                    nomeUnidade = u.NomeUnidade,
                    tipo = u.Tipo,
                    cidade = u.Cidade ?? "",
                    leitosDisponiveis = _context.Leitos
                        .Where(l => l.IdHospital == u.IdUnidade)
                        .Sum(l => (int?)l.Disponiveis) ?? 0,
                    leitosTotal = _context.Leitos
                        .Where(l => l.IdHospital == u.IdUnidade)
                        .Sum(l => (int?)l.Total) ?? 0,
                    transferenciasAtivas = _context.Transferencia
                        .Count(t => (t.IdUpa == u.IdUnidade ||
                                    (t.IdLeitoNavigation != null && t.IdLeitoNavigation.IdHospital == u.IdUnidade)) &&
                                    t.Status != "Admitido" &&
                                    t.Status != "Cancelado")
                })
                .ToListAsync();

            return Ok(unidades);
        }

        [HttpPost("/api/UnidadeSaude")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> CriarApi([FromBody] UnidadeSaudeRequest request)
        {
            if (request == null ||
                string.IsNullOrWhiteSpace(request.NomeUnidade) ||
                string.IsNullOrWhiteSpace(request.Tipo) ||
                string.IsNullOrWhiteSpace(request.Cidade))
            {
                return BadRequest("Preencha o nome da unidade, o tipo e a cidade.");
            }

            string tipoNormalizado = request.Tipo.Trim().ToUpperInvariant();
            if (tipoNormalizado != "UPA" && tipoNormalizado != "HOSPITAL")
            {
                return BadRequest("O tipo da unidade deve ser UPA ou HOSPITAL.");
            }

            var novaUnidade = new UnidadeSaude
            {
                NomeUnidade = request.NomeUnidade.Trim(),
                Tipo = tipoNormalizado,
                Cidade = request.Cidade.Trim()
            };

            try
            {
                _context.UnidadeSaudes.Add(novaUnidade);
                await _context.SaveChangesAsync();

                return Ok(new
                {
                    idUnidade = novaUnidade.IdUnidade,
                    nomeUnidade = novaUnidade.NomeUnidade,
                    tipo = novaUnidade.Tipo,
                    cidade = novaUnidade.Cidade
                });
            }
            catch (DbUpdateException)
            {
                return StatusCode(500, "Não foi possível salvar a unidade no banco de dados.");
            }
        }

        [HttpPut("/api/UnidadeSaude/{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> AtualizarApi(int id, [FromBody] UnidadeSaudeRequest request)
        {
            if (request == null ||
                string.IsNullOrWhiteSpace(request.NomeUnidade) ||
                string.IsNullOrWhiteSpace(request.Tipo) ||
                string.IsNullOrWhiteSpace(request.Cidade))
            {
                return BadRequest("Preencha o nome da unidade, o tipo e a cidade.");
            }

            string tipoNormalizado = request.Tipo.Trim().ToUpperInvariant();
            if (tipoNormalizado != "UPA" && tipoNormalizado != "HOSPITAL")
            {
                return BadRequest("O tipo da unidade deve ser UPA ou HOSPITAL.");
            }

            var unidade = await _context.UnidadeSaudes.FindAsync(id);
            if (unidade == null)
            {
                return NotFound("Unidade de saúde não encontrada.");
            }

            unidade.NomeUnidade = request.NomeUnidade.Trim();
            unidade.Tipo = tipoNormalizado;
            unidade.Cidade = request.Cidade.Trim();

            try
            {
                await _context.SaveChangesAsync();
                return Ok(new
                {
                    idUnidade = unidade.IdUnidade,
                    nomeUnidade = unidade.NomeUnidade,
                    tipo = unidade.Tipo,
                    cidade = unidade.Cidade
                });
            }
            catch (DbUpdateException)
            {
                return StatusCode(500, "Não foi possível atualizar a unidade no banco de dados.");
            }
        }

        [HttpDelete("/api/UnidadeSaude/{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> ExcluirApi(int id)
        {
            var unidade = await _context.UnidadeSaudes.FindAsync(id);
            if (unidade == null)
            {
                return NotFound("Unidade de saúde não encontrada.");
            }

            try
            {
                _context.UnidadeSaudes.Remove(unidade);
                await _context.SaveChangesAsync();
                return Ok(new { mensagem = "Unidade excluída com sucesso." });
            }
            catch (DbUpdateException)
            {
                return BadRequest("Não é possível excluir esta unidade porque existem gestores, leitos ou transferências vinculados a ela.");
            }
        }

        // ==========================================
        // ROTAS MVC ORIGINAIS
        // ==========================================

        // GET: UnidadeSaude
        public async Task<IActionResult> Index()
        {
            return _context.UnidadeSaudes != null
                ? View(await _context.UnidadeSaudes.ToListAsync())
                : Problem("Entity set 'VitaLinkContext.UnidadeSaudes' is null.");
        }

        // GET: UnidadeSaude/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null || _context.UnidadeSaudes == null)
            {
                return NotFound();
            }

            var unidadeSaude = await _context.UnidadeSaudes
                .FirstOrDefaultAsync(m => m.IdUnidade == id);

            if (unidadeSaude == null)
            {
                return NotFound();
            }

            return View(unidadeSaude);
        }

        // GET: UnidadeSaude/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: UnidadeSaude/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdUnidade,NomeUnidade,Tipo,Cidade")] UnidadeSaude unidadeSaude)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    _context.Add(unidadeSaude);
                    await _context.SaveChangesAsync();
                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateException)
                {
                    ModelState.AddModelError(string.Empty, "Não foi possível salvar a unidade. Verifique se o Tipo é UPA ou HOSPITAL.");
                }
            }
            return View(unidadeSaude);
        }

        // GET: UnidadeSaude/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null || _context.UnidadeSaudes == null)
            {
                return NotFound();
            }

            var unidadeSaude = await _context.UnidadeSaudes.FindAsync(id);
            if (unidadeSaude == null)
            {
                return NotFound();
            }
            return View(unidadeSaude);
        }

        // POST: UnidadeSaude/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("IdUnidade,NomeUnidade,Tipo,Cidade")] UnidadeSaude unidadeSaude)
        {
            if (id != unidadeSaude.IdUnidade)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(unidadeSaude);
                    await _context.SaveChangesAsync();
                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!UnidadeSaudeExists(unidadeSaude.IdUnidade))
                    {
                        return NotFound();
                    }
                    throw;
                }
                catch (DbUpdateException)
                {
                    ModelState.AddModelError(string.Empty, "Não foi possível atualizar a unidade. Verifique se o Tipo é UPA ou HOSPITAL.");
                }
            }
            return View(unidadeSaude);
        }

        // GET: UnidadeSaude/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null || _context.UnidadeSaudes == null)
            {
                return NotFound();
            }

            var unidadeSaude = await _context.UnidadeSaudes
                .FirstOrDefaultAsync(m => m.IdUnidade == id);

            if (unidadeSaude == null)
            {
                return NotFound();
            }

            return View(unidadeSaude);
        }

        // POST: UnidadeSaude/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            if (_context.UnidadeSaudes == null)
            {
                return Problem("Entity set 'VitaLinkContext.UnidadeSaudes' is null.");
            }

            var unidadeSaude = await _context.UnidadeSaudes.FindAsync(id);
            if (unidadeSaude == null)
            {
                return RedirectToAction(nameof(Index));
            }

            try
            {
                _context.UnidadeSaudes.Remove(unidadeSaude);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateException)
            {
                ViewBag.Erro = "Não é possível excluir esta unidade porque existem gestores, leitos ou transferências vinculados a ela.";
                return View("Delete", unidadeSaude);
            }
        }

        private bool UnidadeSaudeExists(int id)
        {
            return (_context.UnidadeSaudes?.Any(e => e.IdUnidade == id)).GetValueOrDefault();
        }
    }

    public class UnidadeSaudeRequest
    {
        public string NomeUnidade { get; set; }
        public string Tipo { get; set; }
        public string Cidade { get; set; }
    }
}