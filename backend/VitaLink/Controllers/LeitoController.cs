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
            CarregarHospitais();
            return View();
        }

        // POST: Leito/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdLeito,IdHospital,Especialidade,Total,Disponiveis")] Leito leito)
        {
            ModelState.Remove("IdHospitalNavigation");

            if (leito.Disponiveis > leito.Total)
            {
                ModelState.AddModelError("Disponiveis", "Os leitos disponíveis não podem ser maiores que o total de leitos.");
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Add(leito);
                    await _context.SaveChangesAsync();
                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateException)
                {
                    ModelState.AddModelError(string.Empty, "Não foi possível salvar o registro de leitos. Verifique os valores informados.");
                }
            }

            CarregarHospitais(leito.IdHospital);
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

            CarregarHospitais(leito.IdHospital);
            return View(leito);
        }

        // POST: Leito/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("IdLeito,IdHospital,Especialidade,Total,Disponiveis")] Leito leito)
        {
            if (id != leito.IdLeito)
            {
                return NotFound();
            }

            ModelState.Remove("IdHospitalNavigation");

            if (leito.Disponiveis > leito.Total)
            {
                ModelState.AddModelError("Disponiveis", "Os leitos disponíveis não podem ser maiores que o total de leitos.");
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(leito);
                    await _context.SaveChangesAsync();
                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!LeitoExists(leito.IdLeito))
                    {
                        return NotFound();
                    }
                    throw;
                }
                catch (DbUpdateException)
                {
                    ModelState.AddModelError(string.Empty, "Não foi possível atualizar o registro de leitos.");
                }
            }

            CarregarHospitais(leito.IdHospital);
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
                return Problem("Entity set 'VitaLinkContext.Leitos' is null.");
            }

            var leito = await _context.Leitos
                .Include(l => l.IdHospitalNavigation)
                .FirstOrDefaultAsync(l => l.IdLeito == id);

            if (leito == null)
            {
                return RedirectToAction(nameof(Index));
            }

            try
            {
                _context.Leitos.Remove(leito);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateException)
            {
                ViewBag.Erro = "Não é possível excluir este bloco de leitos porque existem transferências vinculadas a ele.";
                return View("Delete", leito);
            }
        }

        private void CarregarHospitais(int? idHospitalSelecionado = null)
        {
            var hospitais = _context.UnidadeSaudes.Where(u => u.Tipo == "HOSPITAL").ToList();
            if (!hospitais.Any()) hospitais = _context.UnidadeSaudes.ToList();

            ViewData["IdHospital"] = new SelectList(hospitais, "IdUnidade", "NomeUnidade", idHospitalSelecionado);
        }

        private bool LeitoExists(int id)
        {
            return (_context.Leitos?.Any(e => e.IdLeito == id)).GetValueOrDefault();
        }
    }
}