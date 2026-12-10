using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VitaLink.Models;

namespace VitaLink.Controllers.Api
{
    [Authorize]
    [ApiController]
    [Route("api/transferencias")]
    public class TransferenciasApiController : ControllerBase
    {
        private readonly VitaLinkContext _context;

        public TransferenciasApiController(VitaLinkContext context)
        {
            _context = context;
        }

        public record NovaTransferenciaRequest(
            int IdUpa,
            int? IdLeito,
            string Iniciais,
            int Idade,
            string Especialidade,
            int Saturacao,
            int FreqCardiaca,
            int Pressao
        );

        public record AtualizarStatusRequest(string Status, int? IdLeito);

        // GET: api/transferencias?idUpa=1&idHospital=2
        [HttpGet]
        public async Task<IActionResult> Listar([FromQuery] int? idUpa, [FromQuery] int? idHospital)
        {
            var query = _context.Transferencia
                .Include(t => t.IdUpaNavigation)
                .Include(t => t.IdLeitoNavigation)
                    .ThenInclude(l => l.IdHospitalNavigation)
                .AsQueryable();

            if (idUpa.HasValue)
                query = query.Where(t => t.IdUpa == idUpa.Value);

            if (idHospital.HasValue)
                query = query.Where(t => t.IdLeitoNavigation != null && t.IdLeitoNavigation.IdHospital == idHospital.Value);

            var lista = await query
                .OrderByDescending(t => t.Score)
                .ThenByDescending(t => t.CriadoEm)
                .Select(t => new
                {
                    t.IdTransferencia,
                    t.Iniciais,
                    t.Idade,
                    t.Especialidade,
                    t.Saturacao,
                    t.FreqCardiaca,
                    t.Pressao,
                    t.Score,
                    t.Risco,
                    t.Status,
                    t.CriadoEm,
                    t.IdUpa,
                    NomeUpa = t.IdUpaNavigation.NomeUnidade,
                    t.IdLeito,
                    NomeHospital = t.IdLeitoNavigation != null ? t.IdLeitoNavigation.IdHospitalNavigation.NomeUnidade : null
                })
                .ToListAsync();

            return Ok(lista);
        }

        // GET: api/transferencias/5 (Detalhes + Linha do tempo)
        [HttpGet("{id:int}")]
        public async Task<IActionResult> Detalhes(int id)
        {
            var transf = await _context.Transferencia
                .Include(t => t.IdUpaNavigation)
                .Include(t => t.IdLeitoNavigation)
                    .ThenInclude(l => l.IdHospitalNavigation)
                .Include(t => t.Historicos)
                    .ThenInclude(h => h.IdGestorNavigation)
                .FirstOrDefaultAsync(t => t.IdTransferencia == id);

            if (transf == null)
                return NotFound(new { mensagem = "Transferência não encontrada." });

            return Ok(new
            {
                transf.IdTransferencia,
                transf.Iniciais,
                transf.Idade,
                transf.Especialidade,
                transf.Saturacao,
                transf.FreqCardiaca,
                transf.Pressao,
                transf.Score,
                transf.Risco,
                transf.Status,
                transf.CriadoEm,
                Upa = new { transf.IdUpa, transf.IdUpaNavigation.NomeUnidade, transf.IdUpaNavigation.Cidade },
                Destino = transf.IdLeitoNavigation == null ? null : new
                {
                    transf.IdLeito,
                    transf.IdLeitoNavigation.Especialidade,
                    Hospital = transf.IdLeitoNavigation.IdHospitalNavigation.NomeUnidade
                },
                Historico = transf.Historicos
                    .OrderBy(h => h.DataHora)
                    .Select(h => new
                    {
                        h.IdHistorico,
                        h.StatusAntigo,
                        h.StatusNovo,
                        h.DataHora,
                        Gestor = h.IdGestorNavigation.NomeGestor
                    })
            });
        }

        // GET: api/transferencias/hospitais-compativeis?especialidade=UTI+Adulto
        [HttpGet("hospitais-compativeis")]
        public async Task<IActionResult> HospitaisCompativeis([FromQuery] string especialidade)
        {
            var leitos = await _context.Leitos
                .Include(l => l.IdHospitalNavigation)
                .Where(l => l.Disponiveis > 0 &&
                           (string.IsNullOrEmpty(especialidade) || l.Especialidade == especialidade))
                .OrderByDescending(l => l.Disponiveis)
                .Select(l => new
                {
                    l.IdLeito,
                    l.Especialidade,
                    l.Disponiveis,
                    l.Total,
                    IdHospital = l.IdHospital,
                    NomeHospital = l.IdHospitalNavigation.NomeUnidade,
                    Cidade = l.IdHospitalNavigation.Cidade
                })
                .ToListAsync();

            return Ok(leitos);
        }

        // POST: api/transferencias
        [HttpPost]
        public async Task<IActionResult> Criar([FromBody] NovaTransferenciaRequest req)
        {
            if (string.IsNullOrWhiteSpace(req.Iniciais) || string.IsNullOrWhiteSpace(req.Especialidade))
                return BadRequest(new { mensagem = "Iniciais e especialidade são obrigatórios." });

            var (score, risco) = CalcularTriagem(req.Saturacao, req.FreqCardiaca, req.Pressao);

            if (req.IdLeito.HasValue)
            {
                var leito = await _context.Leitos.FindAsync(req.IdLeito.Value);
                if (leito == null || leito.Disponiveis <= 0)
                    return BadRequest(new { mensagem = "Leito selecionado indisponível." });

                leito.Disponiveis -= 1;
            }

            var nova = new Transferencium
            {
                IdUpa = req.IdUpa,
                IdLeito = req.IdLeito,
                Iniciais = req.Iniciais.Trim().ToUpper(),
                Idade = req.Idade,
                Especialidade = req.Especialidade,
                Saturacao = req.Saturacao,
                FreqCardiaca = req.FreqCardiaca,
                Pressao = req.Pressao,
                Score = score,
                Risco = risco,
                Status = req.IdLeito.HasValue ? "LeitoReservado" : "Solicitado",
                CriadoEm = DateTime.Now
            };

            _context.Transferencia.Add(nova);
            await _context.SaveChangesAsync();

            _context.Historicos.Add(new Historico
            {
                IdTransferencia = nova.IdTransferencia,
                IdGestor = ObterIdGestorLogado(),
                StatusAntigo = null,
                StatusNovo = nova.Status,
                DataHora = DateTime.Now
            });
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(Detalhes), new { id = nova.IdTransferencia }, nova);
        }

        // PATCH: api/transferencias/5/status
        [HttpPatch("{id:int}/status")]
        public async Task<IActionResult> AtualizarStatus(int id, [FromBody] AtualizarStatusRequest req)
        {
            var transf = await _context.Transferencia.FindAsync(id);
            if (transf == null)
                return NotFound(new { mensagem = "Transferência não encontrada." });

            var statusAntigo = transf.Status;
            int? leitoAntigoId = transf.IdLeito;
            int? leitoNovoId = req.IdLeito ?? transf.IdLeito;

            bool ocupavaAntes = leitoAntigoId.HasValue && statusAntigo != "Cancelado" && statusAntigo != "Solicitado";
            bool ocupaAgora = leitoNovoId.HasValue && req.Status != "Cancelado" && req.Status != "Solicitado";

            if (ocupavaAntes && (!ocupaAgora || leitoAntigoId != leitoNovoId))
            {
                var leitoAntigo = await _context.Leitos.FindAsync(leitoAntigoId!.Value);
                if (leitoAntigo != null && leitoAntigo.Disponiveis < leitoAntigo.Total)
                    leitoAntigo.Disponiveis += 1;
            }

            if (ocupaAgora && (!ocupavaAntes || leitoAntigoId != leitoNovoId))
            {
                var leitoNovo = await _context.Leitos.FindAsync(leitoNovoId!.Value);
                if (leitoNovo == null || leitoNovo.Disponiveis <= 0)
                    return BadRequest(new { mensagem = "Leito sem vagas disponíveis." });

                leitoNovo.Disponiveis -= 1;
            }

            transf.IdLeito = leitoNovoId;
            transf.Status = req.Status;

            if (statusAntigo != req.Status)
            {
                _context.Historicos.Add(new Historico
                {
                    IdTransferencia = transf.IdTransferencia,
                    IdGestor = ObterIdGestorLogado(),
                    StatusAntigo = statusAntigo,
                    StatusNovo = req.Status,
                    DataHora = DateTime.Now
                });
            }

            await _context.SaveChangesAsync();
            return Ok(new { transf.IdTransferencia, transf.Status, transf.IdLeito });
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
            return int.TryParse(claim, out int id) ? id : _context.Gestors.Select(g => g.IdGestor).FirstOrDefault();
        }
    }
}