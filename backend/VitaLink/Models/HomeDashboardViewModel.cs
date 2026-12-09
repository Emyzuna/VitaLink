using System;
using System.Collections.Generic;

namespace VitaLink.Models
{
    public class HomeDashboardViewModel
    {
        // Contexto do usuário e da unidade (Sidebar e Cabeçalho)
        public string NomeGestor { get; set; }
        public string PrimeiroNome { get; set; }
        public string PerfilExibicao { get; set; }
        public string NomeUnidade { get; set; }
        public string TipoUnidade { get; set; }
        public string HorarioAtualizacao { get; set; }

        // 4 Cards de KPIs
        public int TransferenciasEmAndamento { get; set; }
        public int AguardamReserva { get; set; }
        public int SolicitacoesSemLeito { get; set; }
        public int PacientesEmTransito { get; set; }
        public int AdmitidosHoje { get; set; }

        // Banner de Alerta
        public int SolicitacoesAltoRiscoSemVaga { get; set; }

        // Contadores das Abas
        public int TotalTodas { get; set; }
        public int TotalSolicitado { get; set; }
        public int TotalLeitoReservado { get; set; }
        public int TotalEmTransito { get; set; }

        // Filtros Ativos
        public string StatusSelecionado { get; set; }
        public string EspecialidadeSelecionada { get; set; }
        public List<string> EspecialidadesDisponiveis { get; set; } = new();

        // Tabela de Transferências Prioritárias
        public int TotalExibidas { get; set; }
        public List<TransferenciaPrioritariaItem> Transferencias { get; set; } = new();
    }

    public class TransferenciaPrioritariaItem
    {
        public int IdTransferencia { get; set; }
        public string CodigoSolicitacao { get; set; }   // Ex: VT-2026-0142
        public string Paciente { get; set; }            // Ex: J.P.
        public int Idade { get; set; }
        public int Score { get; set; }
        public string RiscoLabel { get; set; }          // Ex: 86 · Alto
        public string NivelRisco { get; set; }          // Alto, Moderado, Baixo
        public string Especialidade { get; set; }
        public string Destino { get; set; }             // Hospital ou "Aguardando vaga"
        public string Status { get; set; }              // Solicitado, LeitoReservado, EmTransito
        public string StatusLabel { get; set; }         // Solicitado, Leito reservado, Em trânsito
        public string UltimaAtualizacao { get; set; }   // Ex: 14:35
    }
}