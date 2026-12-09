using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VitaLink.Models;

namespace VitaLink.Controllers
{
    [Authorize]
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
            var transferencias = _context.Transferencia
                .Include(t => t.IdLeitoNavigation)
                    .ThenInclude(l => l.IdHospitalNavigation)
                .Include(t => t.IdUpaNavigation);

            return View(await transferencias.ToListAsync());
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
                    .ThenInclude(l => l.IdHospitalNavigation)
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
            CarregarDropdowns();
            return View();
        }

        // POST: Transferencia/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdTransferencia,IdUpa,IdLeito,Iniciais,Idade,Especialidade,Saturacao,FreqCardiaca,Pressao,Score,Risco,Status,CriadoEm")] Transferencium transferencium)
        {
            ModelState.Remove("IdUpaNavigation");
            ModelState.Remove("IdLeitoNavigation");

            var (score, risco) = CalcularTriagem(transferencium.Saturacao, transferencium.FreqCardiaca, transferencium.Pressao);
            transferencium.Score = score;
            transferencium.Risco = risco;
            transferencium.CriadoEm = DateTime.Now;
            transferencium.Status = transferencium.IdLeito.HasValue ? "LeitoReservado" : "Solicitado";

            if (transferencium.IdLeito.HasValue)
            {
                var leito = await _context.Leitos.FindAsync(transferencium.IdLeito.Value);
                if (leito == null || leito.Disponiveis <= 0)
                {
                    ModelState.AddModelError("IdLeito", "O leito selecionado não possui vagas disponíveis.");
                }
                else
                {
                    leito.Disponiveis -= 1;
                }
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Add(transferencium);
                    await _context.SaveChangesAsync();

                    _context.Historicos.Add(new Historico
                    {
                        IdTransferencia = transferencium.IdTransferencia,
                        IdGestor = ObterIdGestorLogado(),
                        StatusAntigo = null,
                        StatusNovo = transferencium.Status,
                        DataHora = DateTime.Now
                    });
                    await _context.SaveChangesAsync();

                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateException)
                {
                    ModelState.AddModelError(string.Empty, "Não foi possível salvar a transferência. Verifique os campos e tente novamente.");
                }
            }

            CarregarDropdowns(transferencium.IdUpa, transferencium.IdLeito);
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

            CarregarDropdowns(transferencium.IdUpa, transferencium.IdLeito);
            return View(transferencium);
        }

        // POST: Transferencia/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("IdTransferencia,IdUpa,IdLeito,Iniciais,Idade,Especialidade,Saturacao,FreqCardiaca,Pressao,Score,Risco,Status,CriadoEm")] Transferencium transferencium)
        {
            if (id != transferencium.IdTransferencia)
            {
                return NotFound();
            }

            ModelState.Remove("IdUpaNavigation");
            ModelState.Remove("IdLeitoNavigation");

            var original = await _context.Transferencia
                .AsNoTracking()
                .FirstOrDefaultAsync(t => t.IdTransferencia == id);

            if (original == null)
            {
                return NotFound();
            }

            if (!original.IdLeito.HasValue && transferencium.IdLeito.HasValue && transferencium.Status == "Solicitado")
            {
                transferencium.Status = "LeitoReservado";
            }

            bool ocupavaVagaAntes = original.IdLeito.HasValue && original.Status != "Cancelado" && original.Status != "Solicitado";
            bool ocupaVagaAgora = transferencium.IdLeito.HasValue && transferencium.Status != "Cancelado" && transferencium.Status != "Solicitado";

            if (ocupavaVagaAntes && (!ocupaVagaAgora || original.IdLeito != transferencium.IdLeito))
            {
                var leitoAntigo = await _context.Leitos.FindAsync(original.IdLeito.Value);
                if (leitoAntigo != null && leitoAntigo.Disponiveis < leitoAntigo.Total)
                {
                    leitoAntigo.Disponiveis += 1;
                }
            }

            if (ocupaVagaAgora && (!ocupavaVagaAntes || original.IdLeito != transferencium.IdLeito))
            {
                var leitoNovo = await _context.Leitos.FindAsync(transferencium.IdLeito.Value);
                if (leitoNovo == null || leitoNovo.Disponiveis <= 0)
                {
                    ModelState.AddModelError("IdLeito", "O leito selecionado não possui vagas disponíveis.");
                }
                else
                {
                    leitoNovo.Disponiveis -= 1;
                }
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(transferencium);

                    if (original.Status != transferencium.Status)
                    {
                        _context.Historicos.Add(new Historico
                        {
                            IdTransferencia = transferencium.IdTransferencia,
                            IdGestor = ObterIdGestorLogado(),
                            StatusAntigo = original.Status,
                            StatusNovo = transferencium.Status,
                            DataHora = DateTime.Now
                        });
                    }

                    await _context.SaveChangesAsync();
                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!TransferenciumExists(transferencium.IdTransferencia))
                    {
                        return NotFound();
                    }
                    throw;
                }
                catch (DbUpdateException)
                {
                    ModelState.AddModelError(string.Empty, "Não foi possível atualizar a transferência. Verifique os valores de Risco, Status e Score.");
                }
            }

            CarregarDropdowns(transferencium.IdUpa, transferencium.IdLeito);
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
                return Problem("Entity set 'VitaLinkContext.Transferencia' is null.");
            }

            var transferencium = await _context.Transferencia
                .Include(t => t.IdLeitoNavigation)
                .Include(t => t.IdUpaNavigation)
                .FirstOrDefaultAsync(t => t.IdTransferencia == id);

            if (transferencium == null)
            {
                return RedirectToAction(nameof(Index));
            }

            try
            {
                if (transferencium.IdLeito.HasValue && transferencium.Status != "Cancelado" && transferencium.Status != "Solicitado")
                {
                    var leito = await _context.Leitos.FindAsync(transferencium.IdLeito.Value);
                    if (leito != null && leito.Disponiveis < leito.Total)
                    {
                        leito.Disponiveis += 1;
                    }
                }

                _context.Transferencia.Remove(transferencium);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateException)
            {
                ViewBag.Erro = "Não é possível excluir esta transferência porque existem registros de histórico vinculados a ela.";
                return View("Delete", transferencium);
            }
        }

        private void CarregarDropdowns(int? idUpaSelecionada = null, int? idLeitoSelecionado = null)
        {
            var upas = _context.UnidadeSaudes.Where(u => u.Tipo == "UPA").ToList();
            if (!upas.Any()) upas = _context.UnidadeSaudes.ToList();

            ViewData["IdUpa"] = new SelectList(upas, "IdUnidade", "NomeUnidade", idUpaSelecionada);

            var leitos = _context.Leitos
                .Include(l => l.IdHospitalNavigation)
                .Where(l => l.Disponiveis > 0 || l.IdLeito == idLeitoSelecionado)
                .Select(l => new
                {
                    l.IdLeito,
                    Descricao = $"{l.IdHospitalNavigation.NomeUnidade} - {l.Especialidade} ({l.Disponiveis} vagas)"
                })
                .ToList();

            ViewData["IdLeito"] = new SelectList(leitos, "IdLeito", "Descricao", idLeitoSelecionado);
        }

        private static (int score, string risco) CalcularTriagem(int saturacao, int freqCardiaca, int pressao)
        {
            int score = 10;

            if (saturacao < 90) score += 45;
            else if (saturacao <= 93) score += 25;

            if (freqCardiaca > 130 || freqCardiaca < 45) score += 25;
            else if (freqCardiaca > 110) score += 15;

            if (pressao < 90 || pressao > 200) score += 20;
            else if (pressao < 100 || pressao > 160) score += 10;

            score = Math.Min(score, 100);

            string risco = score >= 75 ? "VERMELHO"
                         : score >= 50 ? "LARANJA"
                         : score >= 25 ? "AMARELO"
                         : "VERDE";

            return (score, risco);
        }

        private int ObterIdGestorLogado()
        {
            var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (int.TryParse(claim, out int idGestor))
            {
                return idGestor;
            }
            return _context.Gestors.Select(g => g.IdGestor).FirstOrDefault();
        }

        private bool TransferenciumExists(int id)
        {
            return (_context.Transferencia?.Any(e => e.IdTransferencia == id)).GetValueOrDefault();
        }
    }
}