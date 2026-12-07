using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VitaLink.Models;

namespace VitaLink.Controllers
{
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
            ViewData["IdUniPresente"] = new SelectList(_context.UnidadeSaudes, "IdUnidade", "IdUnidade");
            return View();
        }

        // POST: Gestor/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdGestor,IdUniPresente,NomeGestor,Email,SenhaHash,Perfil")] Gestor gestor)
        {
            if (ModelState.IsValid)
            {
                _context.Add(gestor);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            ViewData["IdUniPresente"] = new SelectList(_context.UnidadeSaudes, "IdUnidade", "IdUnidade", gestor.IdUniPresente);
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
            ViewData["IdUniPresente"] = new SelectList(_context.UnidadeSaudes, "IdUnidade", "IdUnidade", gestor.IdUniPresente);
            return View(gestor);
        }

        // POST: Gestor/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("IdGestor,IdUniPresente,NomeGestor,Email,SenhaHash,Perfil")] Gestor gestor)
        {
            if (id != gestor.IdGestor)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(gestor);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!GestorExists(gestor.IdGestor))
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
            ViewData["IdUniPresente"] = new SelectList(_context.UnidadeSaudes, "IdUnidade", "IdUnidade", gestor.IdUniPresente);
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
                return Problem("Entity set 'VitaLinkContext.Gestors'  is null.");
            }
            var gestor = await _context.Gestors.FindAsync(id);
            if (gestor != null)
            {
                _context.Gestors.Remove(gestor);
            }
            
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool GestorExists(int id)
        {
          return (_context.Gestors?.Any(e => e.IdGestor == id)).GetValueOrDefault();
        }
    }
}
