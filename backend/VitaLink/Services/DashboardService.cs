using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using VitaLink.Models;

namespace VitaLink.Services
{
    public class DashboardService
    {
        private readonly VitaLinkContext _context;

        public DashboardService(VitaLinkContext context)
        {
            _context = context;
        }

        public async Task<HomeDashboardViewModel> ObterDadosHomeAsync(
            ClaimsPrincipal user,
            string statusFiltro = null,
            string especialidadeFiltro = null)
        {
            var nomeCompleto = user.Identity?.Name ?? "Profissional";
            var primeiroNome = nomeCompleto.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? nomeCompleto;
            var perfil = user.FindFirstValue(ClaimTypes.Role) ?? "MedicoUPA";
            var nomeUnidade = user.FindFirstValue("NomeUnidade") ?? "Unidade Conectada";

            int.TryParse(user.FindFirstValue("IdUnidade"), out int idUnidade);

            var unidade = idUnidade > 0
                ? await _context.UnidadeSaudes.FindAsync(idUnidade)
                : null;

            // Base de transferências vinculadas à unidade conectada
            var queryBase = _context.Transferencia
                .Include(t => t.IdUpaNavigation)
                .Include(t => t.IdLeitoNavigation)
                    .ThenInclude(l => l.IdHospitalNavigation)
                .Include(t => t.Historicos)
                .AsQueryable();

            if (unidade != null)
            {
                if (unidade.Tipo == "UPA")
                    queryBase = queryBase.Where(t => t.IdUpa == unidade.IdUnidade);
                else if (unidade.Tipo == "Hospital")
                    queryBase = queryBase.Where(t => t.IdLeitoNavigation != null && t.IdLeitoNavigation.IdHospital == unidade.IdUnidade);
            }

            var todasUnidade = await queryBase.ToListAsync();
            var hoje = DateTime.Today;

            // Separa ativas (em andamento) e admitidas hoje
            var ativas = todasUnidade
                .Where(t => t.Status != "Admitido" && t.Status != "Cancelado")
                .ToList();

            int admitidosHoje = todasUnidade.Count(t =>
                t.Status == "Admitido" &&
                (t.CriadoEm.Date == hoje || t.Historicos.Any(h => h.StatusNovo == "Admitido" && h.DataHora.Date == hoje)));

            int solicitadas = ativas.Count(t => t.Status == "Solicitado");
            int semLeito = ativas.Count(t => t.Status == "Solicitado" || !t.IdLeito.HasValue);
            int leitoReservado = ativas.Count(t => t.Status == "LeitoReservado");
            int emTransito = ativas.Count(t => t.Status == "EmTransito");

            int altoRiscoSemVaga = ativas.Count(t =>
                (t.Status == "Solicitado" || !t.IdLeito.HasValue) &&
                (t.Score >= 75 || t.Risco == "Emergência" || t.Risco == "Muito Urgente"));

            // Especialidades existentes para preencher o dropdown
            var especialidades = ativas
                .Select(t => t.Especialidade)
                .Where(e => !string.IsNullOrWhiteSpace(e))
                .Distinct()
                .OrderBy(e => e)
                .ToList();

            // Aplica filtros da aba (Status) e do dropdown (Especialidade)
            IEnumerable<Transferencium> filtradas = ativas;

            if (!string.IsNullOrWhiteSpace(statusFiltro) && statusFiltro != "Todas")
                filtradas = filtradas.Where(t => t.Status.Equals(statusFiltro, StringComparison.OrdinalIgnoreCase));

            if (!string.IsNullOrWhiteSpace(especialidadeFiltro))
                filtradas = filtradas.Where(t => t.Especialidade.Equals(especialidadeFiltro, StringComparison.OrdinalIgnoreCase));

            var listaOrdenada = filtradas
                .OrderByDescending(t => t.Score)
                .ThenByDescending(t => t.CriadoEm)
                .Select(t =>
                {
                    var ultimaData = t.Historicos.Any()
                        ? t.Historicos.Max(h => h.DataHora)
                        : t.CriadoEm;

                    string nivel = t.Score >= 75 ? "Alto"
                                 : t.Score >= 50 ? "Moderado"
                                 : "Baixo";

                    return new TransferenciaPrioritariaItem
                    {
                        IdTransferencia = t.IdTransferencia,
                        CodigoSolicitacao = $"VT-{t.CriadoEm.Year}-{t.IdTransferencia:D4}",
                        Paciente = t.Iniciais,
                        Idade = t.Idade,
                        Score = t.Score,
                        NivelRisco = nivel,
                        RiscoLabel = $"{t.Score} · {nivel}",
                        Especialidade = t.Especialidade,
                        Destino = t.IdLeitoNavigation?.IdHospitalNavigation?.NomeUnidade ?? "Aguardando vaga",
                        Status = t.Status,
                        StatusLabel = FormatarStatus(t.Status),
                        UltimaAtualizacao = ultimaData.ToString("HH:mm")
                    };
                })
                .ToList();

            return new HomeDashboardViewModel
            {
                NomeGestor = nomeCompleto,
                PrimeiroNome = primeiroNome,
                PerfilExibicao = perfil == "GestorHospital" ? "Gestor Hospitalar" : "Médico Regulador",
                NomeUnidade = unidade?.NomeUnidade ?? nomeUnidade,
                TipoUnidade = unidade?.Tipo ?? "UPA",
                HorarioAtualizacao = DateTime.Now.ToString("HH:mm"),

                TransferenciasEmAndamento = ativas.Count,
                AguardamReserva = solicitadas,
                SolicitacoesSemLeito = semLeito,
                PacientesEmTransito = emTransito,
                AdmitidosHoje = admitidosHoje,

                SolicitacoesAltoRiscoSemVaga = altoRiscoSemVaga,

                TotalTodas = ativas.Count,
                TotalSolicitado = solicitadas,
                TotalLeitoReservado = leitoReservado,
                TotalEmTransito = emTransito,

                StatusSelecionado = string.IsNullOrWhiteSpace(statusFiltro) ? "Todas" : statusFiltro,
                EspecialidadeSelecionada = especialidadeFiltro ?? "",
                EspecialidadesDisponiveis = especialidades,

                TotalExibidas = listaOrdenada.Count,
                Transferencias = listaOrdenada
            };
        }

        private static string FormatarStatus(string status) => status switch
        {
            "Solicitado" => "Solicitado",
            "LeitoReservado" => "Leito reservado",
            "EmTransito" => "Em trânsito",
            "Admitido" => "Admitido",
            "Cancelado" => "Cancelado",
            _ => status
        };
    }
}