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
    public class LeitoController : Controller
    {
        private readonly VitaLinkContext _context;

        public LeitoController(VitaLinkContext context)
        {
            _context = context;
        }

        // GET: Leito
        public async Task<IActionResult> Index()
        {
            var vitaLinkContext = _context.Leitos.Include(l => l.IdHospitalNavigation);
            return View(await vitaLinkContext.ToListAsync());
        }

        // GET: Leito/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null || _context.Leitos == null)
            {
                return NotFound();
            }

            var leito = await _context.Leitos
                .Include(l => l.IdHospitalNavigation)
                .FirstOrDefaultAsync(m => m.IdLeito == id);
            if (leito == null)
            {
                return NotFound();
            }

            return View(leito);
        }

        // GET: Leito/Create
        public IActionResult Create()
        {
            ViewData["IdHospital"] = new SelectList(_context.UnidadeSaudes, "IdUnidade", "IdUnidade");
            return View();
        }

        // POST: Leito/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdLeito,IdHospital,Especialidade,Total,Disponiveis")] Leito leito)
        {
            if (ModelState.IsValid)
            {
                _context.Add(leito);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            ViewData["IdHospital"] = new SelectList(_context.UnidadeSaudes, "IdUnidade", "IdUnidade", leito.IdHospital);
            return View(leito);
        }

        // GET: Leito/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null || _context.Leitos == null)
            {
                return NotFound();
            }

            var leito = await _context.Leitos.FindAsync(id);
            if (leito == null)
            {
                return NotFound();
            }
            ViewData["IdHospital"] = new SelectList(_context.UnidadeSaudes, "IdUnidade", "IdUnidade", leito.IdHospital);
            return View(leito);
        }

        // POST: Leito/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("IdLeito,IdHospital,Especialidade,Total,Disponiveis")] Leito leito)
        {
            if (id != leito.IdLeito)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(leito);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!LeitoExists(leito.IdLeito))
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
            ViewData["IdHospital"] = new SelectList(_context.UnidadeSaudes, "IdUnidade", "IdUnidade", leito.IdHospital);
            return View(leito);
        }

        // GET: Leito/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null || _context.Leitos == null)
            {
                return NotFound();
            }

            var leito = await _context.Leitos
                .Include(l => l.IdHospitalNavigation)
                .FirstOrDefaultAsync(m => m.IdLeito == id);
            if (leito == null)
            {
                return NotFound();
            }

            return View(leito);
        }

        // POST: Leito/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            if (_context.Leitos == null)
            {
                return Problem("Entity set 'VitaLinkContext.Leitos'  is null.");
            }
            var leito = await _context.Leitos.FindAsync(id);
            if (leito != null)
            {
                _context.Leitos.Remove(leito);
            }
            
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool LeitoExists(int id)
        {
          return (_context.Leitos?.Any(e => e.IdLeito == id)).GetValueOrDefault();
        }
    }
}
