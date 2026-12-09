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
            var vitaLinkContext = _context.Historicos
                .Include(h => h.IdGestorNavigation)
                .Include(h => h.IdTransferenciaNavigation);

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
            ViewData["IdGestor"] = new SelectList(_context.Gestors, "IdGestor", "NomeGestor");
            ViewData["IdTransferencia"] = new SelectList(_context.Transferencia, "IdTransferencia", "Iniciais");
            return View();
        }

        // POST: Historico/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdHistorico,IdTransferencia,IdGestor,StatusAntigo,StatusNovo,DataHora")] Historico historico)
        {
            ModelState.Remove("IdGestorNavigation");
            ModelState.Remove("IdTransferenciaNavigation");

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Add(historico);
                    await _context.SaveChangesAsync();
                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateException)
                {
                    ModelState.AddModelError(string.Empty, "Não foi possível salvar o registro de histórico.");
                }
            }

            ViewData["IdGestor"] = new SelectList(_context.Gestors, "IdGestor", "NomeGestor", historico.IdGestor);
            ViewData["IdTransferencia"] = new SelectList(_context.Transferencia, "IdTransferencia", "Iniciais", historico.IdTransferencia);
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

            ViewData["IdGestor"] = new SelectList(_context.Gestors, "IdGestor", "NomeGestor", historico.IdGestor);
            ViewData["IdTransferencia"] = new SelectList(_context.Transferencia, "IdTransferencia", "Iniciais", historico.IdTransferencia);
            return View(historico);
        }

        // POST: Historico/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("IdHistorico,IdTransferencia,IdGestor,StatusAntigo,StatusNovo,DataHora")] Historico historico)
        {
            if (id != historico.IdHistorico)
            {
                return NotFound();
            }

            ModelState.Remove("IdGestorNavigation");
            ModelState.Remove("IdTransferenciaNavigation");

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(historico);
                    await _context.SaveChangesAsync();
                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!HistoricoExists(historico.IdHistorico))
                    {
                        return NotFound();
                    }
                    throw;
                }
                catch (DbUpdateException)
                {
                    ModelState.AddModelError(string.Empty, "Não foi possível atualizar o registro de histórico.");
                }
            }

            ViewData["IdGestor"] = new SelectList(_context.Gestors, "IdGestor", "NomeGestor", historico.IdGestor);
            ViewData["IdTransferencia"] = new SelectList(_context.Transferencia, "IdTransferencia", "Iniciais", historico.IdTransferencia);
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
                return Problem("Entity set 'VitaLinkContext.Historicos' is null.");
            }

            var historico = await _context.Historicos
                .Include(h => h.IdGestorNavigation)
                .Include(h => h.IdTransferenciaNavigation)
                .FirstOrDefaultAsync(h => h.IdHistorico == id);

            if (historico == null)
            {
                return RedirectToAction(nameof(Index));
            }

            try
            {
                _context.Historicos.Remove(historico);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateException)
            {
                ViewBag.Erro = "Não é possível excluir este registro de histórico devido a um vínculo no banco de dados.";
                return View("Delete", historico);
            }
        }

        private bool HistoricoExists(int id)
        {
            return (_context.Historicos?.Any(e => e.IdHistorico == id)).GetValueOrDefault();
        }
    }
}