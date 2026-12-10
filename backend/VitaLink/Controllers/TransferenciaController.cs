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

        // ==========================================
        // ENDPOINTS API (JSON) PARA O FRONT-END
        // ==========================================

        [HttpGet("/api/Transferencia")]
        public async Task<IActionResult> ListarApi([FromQuery] string status = null, [FromQuery] string especialidade = null)
        {
            var query = _context.Transferencia
                .Include(t => t.IdUpaNavigation)
                .Include(t => t.IdLeitoNavigation)
                    .ThenInclude(l => l.IdHospitalNavigation)
                .Include(t => t.Historicos)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(status) && !status.Equals("Todas", StringComparison.OrdinalIgnoreCase))
            {
                query = query.Where(t => t.Status == status);
            }

            if (!string.IsNullOrWhiteSpace(especialidade) && !especialidade.Equals("Todas", StringComparison.OrdinalIgnoreCase))
            {
                query = query.Where(t => t.Especialidade == especialidade);
            }

            var lista = await query
                .OrderByDescending(t => t.Score)
                .ThenByDescending(t => t.CriadoEm)
                .Select(t => new
                {
                    idTransferencia = t.IdTransferencia,
                    codigoSolicitacao = $"VT-{t.CriadoEm.Year}-{t.IdTransferencia:D4}",
                    paciente = t.Iniciais,
                    idade = t.Idade,
                    especialidade = t.Especialidade,
                    saturacao = t.Saturacao,
                    freqCardiaca = t.FreqCardiaca,
                    pressao = t.Pressao,
                    score = t.Score,
                    risco = t.Risco,
                    status = t.Status,
                    upaOrigem = t.IdUpaNavigation != null ? t.IdUpaNavigation.NomeUnidade : "UPA",
                    hospitalDestino = t.IdLeitoNavigation != null && t.IdLeitoNavigation.IdHospitalNavigation != null
                        ? t.IdLeitoNavigation.IdHospitalNavigation.NomeUnidade
                        : null,
                    criadoEm = t.CriadoEm
                })
                .ToListAsync();

            return Ok(lista);
        }

        [HttpGet("/api/Transferencia/leitos-disponiveis")]
        public async Task<IActionResult> ListarLeitosDisponiveisApi([FromQuery] string especialidade = null)
        {
            var query = _context.Leitos
                .Include(l => l.IdHospitalNavigation)
                .Where(l => l.Disponiveis > 0)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(especialidade))
            {
                query = query.Where(l => l.Especialidade.ToLower() == especialidade.Trim().ToLower());
            }

            var leitos = await query
                .OrderByDescending(l => l.Disponiveis)
                .Select(l => new
                {
                    idLeito = l.IdLeito,
                    idHospital = l.IdHospital,
                    nomeHospital = l.IdHospitalNavigation != null ? l.IdHospitalNavigation.NomeUnidade : "Hospital",
                    cidade = l.IdHospitalNavigation != null ? l.IdHospitalNavigation.Cidade : "",
                    especialidade = l.Especialidade,
                    disponiveis = l.Disponiveis,
                    total = l.Total
                })
                .ToListAsync();

            return Ok(leitos);
        }

        [HttpPost("/api/Transferencia")]
        public async Task<IActionResult> CriarTransferenciaApi([FromBody] NovaTransferenciaRequest request)
        {
            if (request == null ||
                string.IsNullOrWhiteSpace(request.Paciente) ||
                request.Idade <= 0 ||
                string.IsNullOrWhiteSpace(request.Especialidade))
            {
                return BadRequest("Preencha os dados obrigatórios do paciente e a especialidade.");
            }

            int idUpa = await ResolverIdUpaAsync(request.IdUpa);
            if (idUpa <= 0)
            {
                return BadRequest("Nenhuma UPA solicitante válida encontrada no sistema.");
            }

            var (score, risco) = CalcularTriagem(request.Saturacao, request.FreqCardiaca, request.Pressao);
            string statusInicial = request.IdLeito.HasValue ? "LeitoReservado" : "Solicitado";

            if (request.IdLeito.HasValue)
            {
                var leito = await _context.Leitos.FindAsync(request.IdLeito.Value);
                if (leito == null || leito.Disponiveis <= 0)
                {
                    return BadRequest("O leito selecionado não possui mais vagas disponíveis.");
                }
                leito.Disponiveis -= 1;
            }

            var novaTransferencia = new Transferencium
            {
                IdUpa = idUpa,
                IdLeito = request.IdLeito,
                Iniciais = request.Paciente.Trim(),
                Idade = request.Idade,
                Especialidade = request.Especialidade.Trim(),
                Saturacao = request.Saturacao,
                FreqCardiaca = request.FreqCardiaca,
                Pressao = request.Pressao,
                Score = score,
                Risco = risco,
                Status = statusInicial,
                CriadoEm = DateTime.Now
            };

            try
            {
                _context.Transferencia.Add(novaTransferencia);
                await _context.SaveChangesAsync();

                _context.Historicos.Add(new Historico
                {
                    IdTransferencia = novaTransferencia.IdTransferencia,
                    IdGestor = ObterIdGestorLogado(),
                    StatusAntigo = null,
                    StatusNovo = statusInicial,
                    DataHora = DateTime.Now
                });
                await _context.SaveChangesAsync();

                return Ok(new
                {
                    idTransferencia = novaTransferencia.IdTransferencia,
                    codigoSolicitacao = $"VT-{novaTransferencia.CriadoEm.Year}-{novaTransferencia.IdTransferencia:D4}",
                    score = novaTransferencia.Score,
                    risco = novaTransferencia.Risco,
                    status = novaTransferencia.Status
                });
            }
            catch (DbUpdateException)
            {
                return StatusCode(500, "Erro ao salvar a solicitação no banco de dados.");
            }
        }

        [HttpPut("/api/Transferencia/{id}/status")]
        public async Task<IActionResult> AtualizarStatusApi(int id, [FromBody] AtualizarStatusTransferenciaRequest request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.NovoStatus))
            {
                return BadRequest("Informe o novo status da transferência.");
            }

            var transferencia = await _context.Transferencia
                .Include(t => t.IdLeitoNavigation)
                .FirstOrDefaultAsync(t => t.IdTransferencia == id);

            if (transferencia == null)
            {
                return NotFound("Transferência não encontrada.");
            }

            string statusAntigo = transferencia.Status;
            string novoStatus = request.NovoStatus.Trim();

            if (statusAntigo == novoStatus)
            {
                return Ok(new { mensagem = "Status já atualizado.", status = transferencia.Status });
            }

            // Se cancelar uma transferência que ocupava vaga, devolve o leito
            bool ocupavaVaga = transferencia.IdLeito.HasValue &&
                               (statusAntigo == "LeitoReservado" || statusAntigo == "EmTransito");

            if (ocupavaVaga && novoStatus == "Cancelado")
            {
                var leito = await _context.Leitos.FindAsync(transferencia.IdLeito.Value);
                if (leito != null && leito.Disponiveis < leito.Total)
                {
                    leito.Disponiveis += 1;
                }
            }

            transferencia.Status = novoStatus;

            _context.Historicos.Add(new Historico
            {
                IdTransferencia = transferencia.IdTransferencia,
                IdGestor = ObterIdGestorLogado(),
                StatusAntigo = statusAntigo,
                StatusNovo = novoStatus,
                DataHora = DateTime.Now
            });

            await _context.SaveChangesAsync();

            return Ok(new
            {
                idTransferencia = transferencia.IdTransferencia,
                statusAntigo,
                statusNovo = transferencia.Status
            });
        }

        private async Task<int> ResolverIdUpaAsync(int? idUpaInformado)
        {
            if (idUpaInformado.HasValue && idUpaInformado.Value > 0)
                return idUpaInformado.Value;

            if (int.TryParse(User.FindFirstValue("IdUnidade"), out int idUnidadeUsuario) && idUnidadeUsuario > 0)
            {
                var unidade = await _context.UnidadeSaudes.FindAsync(idUnidadeUsuario);
                if (unidade != null && unidade.Tipo.Equals("UPA", StringComparison.OrdinalIgnoreCase))
                    return unidade.IdUnidade;
            }

            return await _context.UnidadeSaudes
                .Where(u => u.Tipo == "UPA")
                .Select(u => u.IdUnidade)
                .FirstOrDefaultAsync();
        }

        // ==========================================
        // ROTAS MVC ORIGINAIS
        // ==========================================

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

        private static (int score, string risco) CalcularTriagem(int spo2, int fc, int pas)
        {
            int pontosSat = 0;
            int pontosFc = 0;
            int pontosPas = 0;

            if (spo2 <= 85)
                pontosSat = 100;
            else if (spo2 < 95)
                pontosSat = (int)Math.Round(((95.0 - spo2) / (95.0 - 85.0)) * 100.0);

            if (fc <= 40 || fc >= 150)
                pontosFc = 100;
            else if (fc < 60)
                pontosFc = (int)Math.Round(((60.0 - fc) / (60.0 - 40.0)) * 100.0);
            else if (fc > 100)
                pontosFc = (int)Math.Round(((fc - 100.0) / (150.0 - 100.0)) * 100.0);

            if (pas <= 75 || pas >= 220)
                pontosPas = 100;
            else if (pas < 100)
                pontosPas = (int)Math.Round(((100.0 - pas) / (100.0 - 75.0)) * 100.0);
            else if (pas > 140)
                pontosPas = (int)Math.Round(((pas - 140.0) / (220.0 - 140.0)) * 100.0);

            int score = Math.Min(pontosSat + pontosFc + pontosPas, 100);

            string risco = score >= 75 ? "VERMELHO"
                         : score >= 50 ? "LARANJA"
                         : "AMARELO";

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

    public class NovaTransferenciaRequest
    {
        public int? IdUpa { get; set; }
        public int? IdLeito { get; set; }
        public string Paciente { get; set; }
        public int Idade { get; set; }
        public string Especialidade { get; set; }
        public int Saturacao { get; set; }
        public int FreqCardiaca { get; set; }
        public int Pressao { get; set; }
        public string Prontuario { get; set; }
        public string ResumoClinico { get; set; }
    }

    public class AtualizarStatusTransferenciaRequest
    {
        public string NovoStatus { get; set; }
    }
}