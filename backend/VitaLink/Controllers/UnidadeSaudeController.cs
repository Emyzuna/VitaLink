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
}