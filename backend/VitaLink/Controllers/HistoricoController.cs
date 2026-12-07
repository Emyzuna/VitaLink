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
    public class HistoricoController : Controller
    {
        private readonly VitaLinkContext _context;

        public HistoricoController(VitaLinkContext context)
        {
            _context = context;
        }

        // GET: Historico
        public async Task<IActionResult> Index()
        {
            var vitaLinkContext = _context.Historicos.Include(h => h.IdGestorNavigation).Include(h => h.IdTransferenciaNavigation);
            return View(await vitaLinkContext.ToListAsync());
        }

        // GET: Historico/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null || _context.Historicos == null)
            {
                return NotFound();
            }

            var historico = await _context.Historicos
                .Include(h => h.IdGestorNavigation)
                .Include(h => h.IdTransferenciaNavigation)
                .FirstOrDefaultAsync(m => m.IdHistorico == id);
            if (historico == null)
            {
                return NotFound();
            }

            return View(historico);
        }

        // GET: Historico/Create
        public IActionResult Create()
        {
            ViewData["IdGestor"] = new SelectList(_context.Gestors, "IdGestor", "IdGestor");
            ViewData["IdTransferencia"] = new SelectList(_context.Transferencia, "IdTransferencia", "IdTransferencia");
            return View();
        }

        // POST: Historico/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdHistorico,IdTransferencia,IdGestor,StatusAntigo,StatusNovo,DataHora")] Historico historico)
        {
            if (ModelState.IsValid)
            {
                _context.Add(historico);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            ViewData["IdGestor"] = new SelectList(_context.Gestors, "IdGestor", "IdGestor", historico.IdGestor);
            ViewData["IdTransferencia"] = new SelectList(_context.Transferencia, "IdTransferencia", "IdTransferencia", historico.IdTransferencia);
            return View(historico);
        }

        // GET: Historico/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null || _context.Historicos == null)
            {
                return NotFound();
            }

            var historico = await _context.Historicos.FindAsync(id);
            if (historico == null)
            {
                return NotFound();
            }
            ViewData["IdGestor"] = new SelectList(_context.Gestors, "IdGestor", "IdGestor", historico.IdGestor);
            ViewData["IdTransferencia"] = new SelectList(_context.Transferencia, "IdTransferencia", "IdTransferencia", historico.IdTransferencia);
            return View(historico);
        }

        // POST: Historico/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("IdHistorico,IdTransferencia,IdGestor,StatusAntigo,StatusNovo,DataHora")] Historico historico)
        {
            if (id != historico.IdHistorico)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(historico);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!HistoricoExists(historico.IdHistorico))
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
            ViewData["IdGestor"] = new SelectList(_context.Gestors, "IdGestor", "IdGestor", historico.IdGestor);
            ViewData["IdTransferencia"] = new SelectList(_context.Transferencia, "IdTransferencia", "IdTransferencia", historico.IdTransferencia);
            return View(historico);
        }

        // GET: Historico/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null || _context.Historicos == null)
            {
                return NotFound();
            }

            var historico = await _context.Historicos
                .Include(h => h.IdGestorNavigation)
                .Include(h => h.IdTransferenciaNavigation)
                .FirstOrDefaultAsync(m => m.IdHistorico == id);
            if (historico == null)
            {
                return NotFound();
            }

            return View(historico);
        }

        // POST: Historico/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            if (_context.Historicos == null)
            {
                return Problem("Entity set 'VitaLinkContext.Historicos'  is null.");
            }
            var historico = await _context.Historicos.FindAsync(id);
            if (historico != null)
            {
                _context.Historicos.Remove(historico);
            }
            
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool HistoricoExists(int id)
        {
          return (_context.Historicos?.Any(e => e.IdHistorico == id)).GetValueOrDefault();
        }
    }
}
