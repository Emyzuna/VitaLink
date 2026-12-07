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
    public class TransferenciaController : Controller
    {
        private readonly VitaLinkContext _context;

        public TransferenciaController(VitaLinkContext context)
        {
            _context = context;
        }

        // GET: Transferencia
        public async Task<IActionResult> Index()
        {
            var vitaLinkContext = _context.Transferencia.Include(t => t.IdLeitoNavigation).Include(t => t.IdUpaNavigation);
            return View(await vitaLinkContext.ToListAsync());
        }

        // GET: Transferencia/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null || _context.Transferencia == null)
            {
                return NotFound();
            }

            var transferencium = await _context.Transferencia
                .Include(t => t.IdLeitoNavigation)
                .Include(t => t.IdUpaNavigation)
                .FirstOrDefaultAsync(m => m.IdTransferencia == id);
            if (transferencium == null)
            {
                return NotFound();
            }

            return View(transferencium);
        }

        // GET: Transferencia/Create
        public IActionResult Create()
        {
            ViewData["IdLeito"] = new SelectList(_context.Leitos, "IdLeito", "IdLeito");
            ViewData["IdUpa"] = new SelectList(_context.UnidadeSaudes, "IdUnidade", "IdUnidade");
            return View();
        }

        // POST: Transferencia/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdTransferencia,IdUpa,IdLeito,Iniciais,Idade,Especialidade,Saturacao,FreqCardiaca,Pressao,Score,Risco,Status,CriadoEm")] Transferencium transferencium)
        {
            if (ModelState.IsValid)
            {
                _context.Add(transferencium);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            ViewData["IdLeito"] = new SelectList(_context.Leitos, "IdLeito", "IdLeito", transferencium.IdLeito);
            ViewData["IdUpa"] = new SelectList(_context.UnidadeSaudes, "IdUnidade", "IdUnidade", transferencium.IdUpa);
            return View(transferencium);
        }

        // GET: Transferencia/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null || _context.Transferencia == null)
            {
                return NotFound();
            }

            var transferencium = await _context.Transferencia.FindAsync(id);
            if (transferencium == null)
            {
                return NotFound();
            }
            ViewData["IdLeito"] = new SelectList(_context.Leitos, "IdLeito", "IdLeito", transferencium.IdLeito);
            ViewData["IdUpa"] = new SelectList(_context.UnidadeSaudes, "IdUnidade", "IdUnidade", transferencium.IdUpa);
            return View(transferencium);
        }

        // POST: Transferencia/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("IdTransferencia,IdUpa,IdLeito,Iniciais,Idade,Especialidade,Saturacao,FreqCardiaca,Pressao,Score,Risco,Status,CriadoEm")] Transferencium transferencium)
        {
            if (id != transferencium.IdTransferencia)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(transferencium);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!TransferenciumExists(transferencium.IdTransferencia))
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
            ViewData["IdLeito"] = new SelectList(_context.Leitos, "IdLeito", "IdLeito", transferencium.IdLeito);
            ViewData["IdUpa"] = new SelectList(_context.UnidadeSaudes, "IdUnidade", "IdUnidade", transferencium.IdUpa);
            return View(transferencium);
        }

        // GET: Transferencia/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null || _context.Transferencia == null)
            {
                return NotFound();
            }

            var transferencium = await _context.Transferencia
                .Include(t => t.IdLeitoNavigation)
                .Include(t => t.IdUpaNavigation)
                .FirstOrDefaultAsync(m => m.IdTransferencia == id);
            if (transferencium == null)
            {
                return NotFound();
            }

            return View(transferencium);
        }

        // POST: Transferencia/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            if (_context.Transferencia == null)
            {
                return Problem("Entity set 'VitaLinkContext.Transferencia'  is null.");
            }
            var transferencium = await _context.Transferencia.FindAsync(id);
            if (transferencium != null)
            {
                _context.Transferencia.Remove(transferencium);
            }
            
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool TransferenciumExists(int id)
        {
          return (_context.Transferencia?.Any(e => e.IdTransferencia == id)).GetValueOrDefault();
        }
    }
}
