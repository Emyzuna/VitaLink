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

        // GET: Gestor
        public async Task<IActionResult> Index()
        {
            var vitaLinkContext = _context.Gestors.Include(g => g.IdUniPresenteNavigation);
            return View(await vitaLinkContext.ToListAsync());
        }

        // GET: Gestor/Details/5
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

        // GET: Gestor/Create
        public IActionResult Create()
        {
            ViewData["IdUniPresente"] = new SelectList(_context.UnidadeSaudes, "IdUnidade", "NomeUnidade");
            return View();
        }

        // POST: Gestor/Create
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

        // GET: Gestor/Edit/5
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

        // POST: Gestor/Edit/5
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

        // GET: Gestor/Delete/5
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

        // POST: Gestor/Delete/5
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
}