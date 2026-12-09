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
    public class LeitoController : Controller
    {
        private readonly VitaLinkContext _context;

        public LeitoController(VitaLinkContext context)
        {
            _context = context;
        }

        // ==========================================
        // ENDPOINTS API (JSON) PARA O FRONT-END
        // ==========================================

        [HttpGet("/api/Leito/hospitais")]
        public async Task<IActionResult> ListarHospitaisApi()
        {
            var hospitais = await _context.UnidadeSaudes
                .Where(u => u.Tipo == "HOSPITAL")
                .OrderBy(u => u.NomeUnidade)
                .Select(u => new
                {
                    idHospital = u.IdUnidade,
                    nomeHospital = u.NomeUnidade,
                    cidade = u.Cidade ?? ""
                })
                .ToListAsync();

            return Ok(hospitais);
        }

        [HttpGet("/api/Leito")]
        public async Task<IActionResult> ListarCapacidadeApi([FromQuery] int? idHospital = null)
        {
            int hospitalAlvoId = await ResolverIdHospitalAsync(idHospital);
            if (hospitalAlvoId <= 0)
            {
                return Ok(new
                {
                    idHospital = 0,
                    nomeHospital = "Nenhum hospital cadastrado",
                    leitos = Array.Empty<object>()
                });
            }

            var hospital = await _context.UnidadeSaudes.FindAsync(hospitalAlvoId);

            var blocosLeitos = await _context.Leitos
                .Where(l => l.IdHospital == hospitalAlvoId)
                .OrderBy(l => l.IdLeito)
                .ToListAsync();

            var idsLeitos = blocosLeitos.Select(l => l.IdLeito).ToList();

            // Conta reservas ativas (LeitoReservado ou EmTransito) vinculadas a cada bloco de leito
            var reservasPorLeito = await _context.Transferencia
                .Where(t => t.IdLeito.HasValue &&
                            idsLeitos.Contains(t.IdLeito.Value) &&
                            (t.Status == "LeitoReservado" || t.Status == "EmTransito"))
                .GroupBy(t => t.IdLeito.Value)
                .Select(g => new { IdLeito = g.Key, Qtd = g.Count() })
                .ToDictionaryAsync(x => x.IdLeito, x => x.Qtd);

            var resultado = blocosLeitos.Select(l =>
            {
                int reservados = reservasPorLeito.TryGetValue(l.IdLeito, out int qtd) ? qtd : 0;
                int ocupados = Math.Max(0, l.Total - l.Disponiveis - reservados);
                int ocupacaoPct = l.Total > 0
                    ? (int)Math.Round((double)ocupados / l.Total * 100)
                    : 0;

                return new
                {
                    idLeito = l.IdLeito,
                    idHospital = l.IdHospital,
                    especialidade = l.Especialidade,
                    total = l.Total,
                    disponiveis = l.Disponiveis,
                    reservados,
                    ocupados,
                    ocupacaoPct
                };
            }).ToList();

            return Ok(new
            {
                idHospital = hospitalAlvoId,
                nomeHospital = hospital != null ? hospital.NomeUnidade : "Hospital",
                leitos = resultado
            });
        }

        [HttpPost("/api/Leito")]
        public async Task<IActionResult> CriarEspecialidadeApi([FromBody] NovoLeitoRequest request)
        {
            if (request == null ||
                request.IdHospital <= 0 ||
                string.IsNullOrWhiteSpace(request.Especialidade))
            {
                return BadRequest("Informe o hospital e a especialidade.");
            }

            if (request.Total < 0 || request.Disponiveis < 0)
            {
                return BadRequest("Os valores de leitos não podem ser negativos.");
            }

            if (request.Disponiveis > request.Total)
            {
                return BadRequest("Os leitos disponíveis não podem ser maiores que o total de leitos.");
            }

            string espTrim = request.Especialidade.Trim();

            bool jaExiste = await _context.Leitos.AnyAsync(l =>
                l.IdHospital == request.IdHospital &&
                l.Especialidade.ToLower() == espTrim.ToLower());

            if (jaExiste)
            {
                return BadRequest($"A especialidade '{espTrim}' já está cadastrada para este hospital.");
            }

            var novoLeito = new Leito
            {
                IdHospital = request.IdHospital,
                Especialidade = espTrim,
                Total = request.Total,
                Disponiveis = request.Disponiveis
            };

            try
            {
                _context.Leitos.Add(novoLeito);
                await _context.SaveChangesAsync();

                return Ok(new
                {
                    idLeito = novoLeito.IdLeito,
                    especialidade = novoLeito.Especialidade,
                    total = novoLeito.Total,
                    disponiveis = novoLeito.Disponiveis
                });
            }
            catch (DbUpdateException)
            {
                return StatusCode(500, "Não foi possível salvar a especialidade no banco de dados.");
            }
        }

        [HttpPut("/api/Leito/capacidade")]
        public async Task<IActionResult> SalvarCapacidadeLoteApi([FromBody] AtualizarCapacidadeRequest request)
        {
            if (request == null || request.Itens == null || !request.Itens.Any())
            {
                return BadRequest("Nenhuma alteração de capacidade enviada.");
            }

            var ids = request.Itens.Select(i => i.IdLeito).ToList();
            var leitosBanco = await _context.Leitos
                .Where(l => ids.Contains(l.IdLeito))
                .ToDictionaryAsync(l => l.IdLeito);

            var reservasPorLeito = await _context.Transferencia
                .Where(t => t.IdLeito.HasValue &&
                            ids.Contains(t.IdLeito.Value) &&
                            (t.Status == "LeitoReservado" || t.Status == "EmTransito"))
                .GroupBy(t => t.IdLeito.Value)
                .Select(g => new { IdLeito = g.Key, Qtd = g.Count() })
                .ToDictionaryAsync(x => x.IdLeito, x => x.Qtd);

            foreach (var item in request.Itens)
            {
                if (!leitosBanco.TryGetValue(item.IdLeito, out var leito))
                {
                    return NotFound($"Bloco de leitos #{item.IdLeito} não encontrado.");
                }

                if (item.Total < 0 || item.Disponiveis < 0)
                {
                    return BadRequest($"Valores inválidos para {leito.Especialidade}.");
                }

                int reservados = reservasPorLeito.TryGetValue(leito.IdLeito, out int qtd) ? qtd : 0;

                if (item.Disponiveis + reservados > item.Total)
                {
                    return BadRequest(
                        $"Em {leito.Especialidade}, disponíveis ({item.Disponiveis}) + reservados ({reservados}) não podem ultrapassar o total ({item.Total})."
                    );
                }

                leito.Total = item.Total;
                leito.Disponiveis = item.Disponiveis;
            }

            try
            {
                await _context.SaveChangesAsync();
                return Ok(new
                {
                    mensagem = "Capacidade sincronizada com a rede.",
                    atualizadoEm = DateTime.Now
                });
            }
            catch (DbUpdateException)
            {
                return StatusCode(500, "Erro ao salvar alterações de capacidade no banco.");
            }
        }

        private async Task<int> ResolverIdHospitalAsync(int? idHospitalInformado)
        {
            if (idHospitalInformado.HasValue && idHospitalInformado.Value > 0)
                return idHospitalInformado.Value;

            if (int.TryParse(User.FindFirstValue("IdUnidade"), out int idUnidadeUsuario) && idUnidadeUsuario > 0)
            {
                var unidade = await _context.UnidadeSaudes.FindAsync(idUnidadeUsuario);
                if (unidade != null && unidade.Tipo.Equals("HOSPITAL", StringComparison.OrdinalIgnoreCase))
                    return unidade.IdUnidade;
            }

            return await _context.UnidadeSaudes
                .Where(u => u.Tipo == "HOSPITAL")
                .OrderBy(u => u.IdUnidade)
                .Select(u => u.IdUnidade)
                .FirstOrDefaultAsync();
        }

        // ==========================================
        // ROTAS MVC ORIGINAIS
        // ==========================================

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

    public class NovoLeitoRequest
    {
        public int IdHospital { get; set; }
        public string Especialidade { get; set; }
        public int Total { get; set; }
        public int Disponiveis { get; set; }
    }

    public class AtualizarCapacidadeRequest
    {
        public int IdHospital { get; set; }
        public List<ItemCapacidadeLeito> Itens { get; set; }
    }

    public class ItemCapacidadeLeito
    {
        public int IdLeito { get; set; }
        public int Total { get; set; }
        public int Disponiveis { get; set; }
    }
}