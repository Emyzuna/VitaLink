import { apiFetch } from "./api.js";

let transferenciasAtivas = [];
let statusSelecionado = "TODAS";
let especialidadeSelecionada = "TODAS";

document.addEventListener("DOMContentLoaded", async () => {
    atualizarData();
    configurarEventos();
    await carregarDashboard();
});

function atualizarData() {
    const agora = new Date();
    const dataFormatada = agora.toLocaleDateString("pt-BR", {
        weekday: "long",
        day: "2-digit",
        month: "long",
        year: "numeric"
    });

    document.getElementById("data-atual").textContent =
        dataFormatada.charAt(0).toUpperCase() + dataFormatada.slice(1);
}

async function carregarDashboard() {
    try {
        const dados = await apiFetch("/Dashboard");
        if (!dados) return;

        // Cabeçalho, usuário e unidade conectada
        document.getElementById("saudacao-plantao").textContent =
            `Bom plantão, ${dados.primeiroNome || "Plantonista"}`;
        document.getElementById("usuario-nome").textContent =
            dados.nomeGestor || "Profissional";
        document.getElementById("usuario-perfil").textContent =
            dados.perfilExibicao || "Regulação";
        document.getElementById("unidade-conectada").textContent =
            dados.nomeUnidade || "Unidade conectada";
        document.getElementById("hora-atualizacao").textContent =
            `Rede atualizada às ${dados.horarioAtualizacao || "--:--"}`;

        const tipoUnidade = (dados.tipoUnidade || "").toUpperCase();
        document.getElementById("label-area").textContent =
            tipoUnidade === "HOSPITAL" ? "ÁREA HOSPITALAR" : "ÁREA DA UPA";

        // 4 Cards de KPI
        document.getElementById("kpi-andamento").textContent = pad2(dados.transferenciasEmAndamento);
        document.getElementById("kpi-andamento-sub").textContent =
            `${dados.aguardamReserva ?? 0} aguardam reserva`;
        document.getElementById("kpi-sem-leito").textContent = pad2(dados.solicitacoesSemLeito);
        document.getElementById("kpi-transito").textContent = pad2(dados.pacientesEmTransito);
        document.getElementById("kpi-admitidos").textContent = pad2(dados.admitidosHoje);

        // Banner de atenção (alto risco sem vaga)
        const banner = document.getElementById("banner-alerta");
        const qtdAltoRisco = dados.solicitacoesAltoRiscoSemVaga ?? 0;
        if (qtdAltoRisco > 0) {
            banner.hidden = false;
            document.getElementById("texto-alerta").textContent =
                `${qtdAltoRisco} solicitações de alto risco aguardam uma vaga. Revise a fila de regulação.`;
        } else {
            banner.hidden = true;
        }

        // Contadores das abas vindos direto do serviço
        document.getElementById("count-todas").textContent = dados.totalTodas ?? 0;
        document.getElementById("count-solicitado").textContent = dados.totalSolicitado ?? 0;
        document.getElementById("count-reservado").textContent = dados.totalLeitoReservado ?? 0;
        document.getElementById("count-transito").textContent = dados.totalEmTransito ?? 0;

        // Dropdown de especialidades
        preencherFiltroEspecialidades(dados.especialidadesDisponiveis || []);

        // Lista de transferências
        transferenciasAtivas = dados.transferencias || [];
        renderizarTabela();
    } catch (erro) {
        console.error("Erro ao carregar dados do dashboard:", erro);
        document.getElementById("tabela-transferencias").innerHTML = `
            <tr>
                <td colspan="6" class="empty-row">
                    Não foi possível carregar as transferências da rede.
                </td>
            </tr>`;
    }
}

function configurarEventos() {
    // Botão Sair
    document.getElementById("btn-sair").addEventListener("click", async () => {
        try {
            await apiFetch("/Auth/logout", { method: "POST" });
        } finally {
            window.location.href = "index.html";
        }
    });

    // Abas de status
    document.querySelectorAll(".tab-btn").forEach((botao) => {
        botao.addEventListener("click", () => {
            document.querySelectorAll(".tab-btn").forEach((b) => b.classList.remove("active"));
            botao.classList.add("active");
            statusSelecionado = botao.dataset.status;
            renderizarTabela();
        });
    });

    // Filtro de especialidade
    document.getElementById("filtro-especialidade").addEventListener("change", (e) => {
        especialidadeSelecionada = e.target.value;
        renderizarTabela();
    });
}

function preencherFiltroEspecialidades(especialidades) {
    const select = document.getElementById("filtro-especialidade");
    select.innerHTML = `<option value="TODAS">Todas as especialidades</option>`;

    especialidades.forEach((esp) => {
        const option = document.createElement("option");
        option.value = esp;
        option.textContent = esp;
        select.appendChild(option);
    });
}

function renderizarTabela() {
    const tbody = document.getElementById("tabela-transferencias");

    const filtradas = transferenciasAtivas.filter((item) => {
        const bateStatus =
            statusSelecionado === "TODAS" || normalizarStatus(item.status) === statusSelecionado;
        const bateEsp =
            especialidadeSelecionada === "TODAS" || item.especialidade === especialidadeSelecionada;
        return bateStatus && bateEsp;
    });

    document.getElementById("resumo-exibicao").textContent =
        `Exibindo ${filtradas.length} de ${transferenciasAtivas.length} transferências ativas`;

    if (filtradas.length === 0) {
        tbody.innerHTML = `
            <tr>
                <td colspan="6" class="empty-row">Nenhuma transferência encontrada para o filtro selecionado.</td>
            </tr>`;
        return;
    }

    tbody.innerHTML = filtradas
        .map((item) => {
            const classeRisco = obterClasseRisco(item.nivelRisco);
            const classeEstado = obterClasseEstado(item.status);
            const aguardando = !item.destino || item.destino === "Aguardando vaga";

            return `
                <tr>
                    <td>
                        <span class="patient-name">${item.paciente} · ${item.idade} anos</span>
                        <span class="patient-code">${item.codigoSolicitacao}</span>
                    </td>
                    <td><span class="badge ${classeRisco}">${item.riscoLabel}</span></td>
                    <td>${item.especialidade || "-"}</td>
                    <td><span class="${aguardando ? "dest-muted" : ""}">${item.destino}</span></td>
                    <td><span class="badge ${classeEstado}">${item.statusLabel}</span></td>
                    <td class="text-right row-time">${item.ultimaAtualizacao || "--:--"} →</td>
                </tr>`;
        })
        .join("");
}

function pad2(valor) {
    return String(valor ?? 0).padStart(2, "0");
}

function normalizarStatus(status) {
    const s = (status || "").toUpperCase();
    if (s.includes("RESERV")) return "RESERVADO";
    if (s.includes("TRANSIT") || s.includes("TRÂNSIT")) return "EM_TRANSITO";
    return "SOLICITADO";
}

function obterClasseRisco(nivelRisco) {
    const nivel = (nivelRisco || "").toLowerCase();
    if (nivel === "alto") return "badge-risco-alto";
    if (nivel === "moderado" || nivel === "médio") return "badge-risco-medio";
    return "badge-risco-baixo";
}

function obterClasseEstado(status) {
    const norm = normalizarStatus(status);
    if (norm === "RESERVADO") return "badge-estado-reservado";
    if (norm === "EM_TRANSITO") return "badge-estado-transito";
    return "badge-estado-solicitado";
}