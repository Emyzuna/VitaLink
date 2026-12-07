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
              return _context.UnidadeSaudes != null ? 
                          View(await _context.UnidadeSaudes.ToListAsync()) :
                          Problem("Entity set 'VitaLinkContext.UnidadeSaudes'  is null.");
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
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdUnidade,NomeUnidade,Tipo,Cidade")] UnidadeSaude unidadeSaude)
        {
            if (ModelState.IsValid)
            {
                _context.Add(unidadeSaude);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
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
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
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
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!UnidadeSaudeExists(unidadeSaude.IdUnidade))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(Index));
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
                return Problem("Entity set 'VitaLinkContext.UnidadeSaudes'  is null.");
            }
            var unidadeSaude = await _context.UnidadeSaudes.FindAsync(id);
            if (unidadeSaude != null)
            {
                _context.UnidadeSaudes.Remove(unidadeSaude);
            }
            
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool UnidadeSaudeExists(int id)
        {
          return (_context.UnidadeSaudes?.Any(e => e.IdUnidade == id)).GetValueOrDefault();
        }
    }
}
