import { apiFetch } from "./api.js";

const ITENS_POR_PAGINA = 6;

let registrosBrutos = [];
let abaAtiva = "TODAS";
let paginaAtual = 1;
let transferenciaSelecionadaId = null;

document.addEventListener("DOMContentLoaded", async () => {
    configurarEventos();
    await carregarPerfilUsuario();
    await carregarHospitaisFiltro();
    await buscarHistorico();
});

async function carregarPerfilUsuario() {
    try {
        const usuario = await apiFetch("/Auth/me");
        if (!usuario) return;

        document.getElementById("usuario-nome").textContent = usuario.nome || "Profissional";
        document.getElementById("usuario-perfil").textContent =
            usuario.perfil === "GestorHospital" ? "Gestor Hospitalar" : "Médico Regulador";

        const nomeUnidade = usuario.nomeUnidade || "Rede VitaLink";
        document.getElementById("unidade-conectada").textContent = nomeUnidade;
        document.getElementById("badge-escopo").textContent = `Escopo: ${nomeUnidade}`;
        document.getElementById("label-area").textContent =
            usuario.perfil === "GestorHospital" ? "ÁREA DO HOSPITAL" : "ÁREA DA UPA";
    } catch (erro) {
        console.error("Erro ao carregar perfil:", erro);
    }
}

async function carregarHospitaisFiltro() {
    try {
        const hospitais = await apiFetch("/Historico/hospitais") || [];
        const select = document.getElementById("filtro-hospital");
        hospitais.forEach((h) => {
            const opt = document.createElement("option");
            opt.value = String(h.idHospital);
            opt.textContent = h.nomeHospital;
            select.appendChild(opt);
        });
    } catch (erro) {
        console.error("Erro ao carregar hospitais:", erro);
    }
}

function configurarEventos() {
    document.getElementById("btn-sair").addEventListener("click", async () => {
        try {
            await apiFetch("/Auth/logout", { method: "POST" });
        } finally {
            window.location.href = "index.html";
        }
    });

    document.getElementById("btn-aplicar-filtros").addEventListener("click", async () => {
        paginaAtual = 1;
        await buscarHistorico();
    });

    document.querySelectorAll(".history-tab").forEach((tab) => {
        tab.addEventListener("click", () => {
            document.querySelectorAll(".history-tab").forEach((t) => t.classList.remove("active"));
            tab.classList.add("active");
            abaAtiva = tab.dataset.tab;
            paginaAtual = 1;
            renderizarTabelaEPaginacao();
        });
    });

    document.getElementById("btn-abrir-detalhes").addEventListener("click", abrirModalDetalhes);
    document.getElementById("btn-fechar-modal").addEventListener("click", fecharModal);
    document.getElementById("modal-btn-fechar").addEventListener("click", fecharModal);
    document.getElementById("modal-detalhes").addEventListener("click", (e) => {
        if (e.target.id === "modal-detalhes") fecharModal();
    });
}

async function buscarHistorico() {
    const periodo = document.getElementById("filtro-periodo").value;
    const status = document.getElementById("filtro-estado").value;
    const especialidade = document.getElementById("filtro-especialidade").value;
    const idHospital = document.getElementById("filtro-hospital").value;

    const params = new URLSearchParams({
        periodo,
        status,
        especialidade,
        idHospital
    });

    try {
        const dados = await apiFetch(`/Historico?${params.toString()}`);
        registrosBrutos = Array.isArray(dados) ? dados : [];

        atualizarContadoresAbas();
        renderizarTabelaEPaginacao();
    } catch (erro) {
        document.getElementById("tabela-historico").innerHTML = `
            <tr><td colspan="6" class="empty-row">Erro ao carregar histórico: ${erro.message}</td></tr>`;
    }
}

function atualizarContadoresAbas() {
    const total = registrosBrutos.length;
    const emAndamento = registrosBrutos.filter(
        (t) => t.status === "Solicitado" || t.status === "LeitoReservado" || t.status === "EmTransito"
    ).length;
    const admitidos = registrosBrutos.filter((t) => t.status === "Admitido").length;

    document.getElementById("tab-todas").textContent = `Todas (${total})`;
    document.getElementById("tab-andamento").textContent = `Em andamento (${emAndamento})`;
    document.getElementById("tab-admitidos").textContent = `Admitidos (${admitidos})`;
}

function obterListaDaAbaAtual() {
    if (abaAtiva === "ANDAMENTO") {
        return registrosBrutos.filter(
            (t) => t.status === "Solicitado" || t.status === "LeitoReservado" || t.status === "EmTransito"
        );
    }
    if (abaAtiva === "ADMITIDOS") {
        return registrosBrutos.filter((t) => t.status === "Admitido");
    }
    return registrosBrutos;
}

function renderizarTabelaEPaginacao() {
    const listaFiltrada = obterListaDaAbaAtual();
    const totalItens = listaFiltrada.length;
    const totalPaginas = Math.max(1, Math.ceil(totalItens / ITENS_POR_PAGINA));

    if (paginaAtual > totalPaginas) paginaAtual = totalPaginas;

    const inicio = (paginaAtual - 1) * ITENS_POR_PAGINA;
    const itensPagina = listaFiltrada.slice(inicio, inicio + ITENS_POR_PAGINA);

    const tbody = document.getElementById("tabela-historico");

    if (itensPagina.length === 0) {
        tbody.innerHTML = `
            <tr>
                <td colspan="6" class="empty-row">Nenhuma transferência encontrada para os filtros selecionados.</td>
            </tr>`;
        document.getElementById("texto-paginacao").textContent = "Exibindo 0 de 0 solicitações";
        document.getElementById("controles-paginacao").innerHTML = "";
        document.getElementById("card-rastreabilidade").hidden = true;
        return;
    }

    // Se a seleção atual não estiver na página visível, seleciona o primeiro item da página
    const aindaVisivel = itensPagina.some((t) => t.idTransferencia === transferenciaSelecionadaId);
    if (!aindaVisivel) {
        transferenciaSelecionadaId = itensPagina[0].idTransferencia;
    }

    tbody.innerHTML = itensPagina
        .map((t) => {
            const selecionado = t.idTransferencia === transferenciaSelecionadaId;
            const estadoInfo = formatarEstado(t.status);
            const destinoTexto = t.hospitalDestino || "Aguardando vaga";
            const horaTexto = formatarHoraCurta(t.ultimaAtualizacao);

            return `
                <tr class="${selecionado ? "selected-row" : ""}" data-id="${t.idTransferencia}">
                    <td><strong>${t.paciente}</strong></td>
                    <td>${t.codigoSolicitacao}</td>
                    <td>${t.especialidade}</td>
                    <td>${destinoTexto}</td>
                    <td><span class="status-pill ${estadoInfo.classe}">${estadoInfo.label}</span></td>
                    <td>${horaTexto}</td>
                </tr>`;
        })
        .join("");

    tbody.querySelectorAll("tr[data-id]").forEach((row) => {
        row.addEventListener("click", () => {
            transferenciaSelecionadaId = parseInt(row.dataset.id, 10);
            renderizarTabelaEPaginacao();
        });
    });

    document.getElementById("texto-paginacao").textContent =
        `Exibindo ${itensPagina.length} de ${totalItens} solicitações`;

    renderizarBotoesPaginacao(totalPaginas);

    const itemSelecionado = itensPagina.find((t) => t.idTransferencia === transferenciaSelecionadaId) || itensPagina[0];
    renderizarRastreabilidade(itemSelecionado);
}

function renderizarBotoesPaginacao(totalPaginas) {
    const container = document.getElementById("controles-paginacao");
    if (totalPaginas <= 1) {
        container.innerHTML = "";
        return;
    }

    let html = `<button type="button" class="page-btn" data-page="${paginaAtual - 1}" ${paginaAtual === 1 ? "disabled" : ""}>←</button>`;

    for (let p = 1; p <= totalPaginas; p++) {
        html += `<button type="button" class="page-btn ${p === paginaAtual ? "active" : ""}" data-page="${p}">${p}</button>`;
    }

    html += `<button type="button" class="page-btn" data-page="${paginaAtual + 1}" ${paginaAtual === totalPaginas ? "disabled" : ""}>→</button>`;

    container.innerHTML = html;

    container.querySelectorAll(".page-btn[data-page]").forEach((btn) => {
        btn.addEventListener("click", () => {
            const novaPagina = parseInt(btn.dataset.page, 10);
            if (novaPagina >= 1 && novaPagina <= totalPaginas) {
                paginaAtual = novaPagina;
                renderizarTabelaEPaginacao();
            }
        });
    });
}

function renderizarRastreabilidade(t) {
    const card = document.getElementById("card-rastreabilidade");
    if (!t) {
        card.hidden = true;
        return;
    }

    card.hidden = false;
    document.getElementById("trace-titulo").textContent = `Rastreabilidade · ${t.codigoSolicitacao}`;
    document.getElementById("trace-subtitulo").textContent =
        `${t.paciente} · ${t.upaOrigem} → ${t.hospitalDestino || "Aguardando definição"}`;

    const etapasBase = [
        { chave: "Solicitado", titulo: "Solicitado" },
        { chave: "LeitoReservado", titulo: "Leito reservado" },
        { chave: "EmTransito", titulo: "Em trânsito" },
        { chave: "Admitido", titulo: "Admitido" }
    ];

    const mapaEventos = {};
    (t.eventos || []).forEach((ev) => {
        mapaEventos[ev.statusNovo] = ev;
    });

    // Garante que a etapa inicial "Solicitado" apareça concluída mesmo se a reserva foi imediata
    if (!mapaEventos["Solicitado"]) {
        const primeiroGestor = t.eventos && t.eventos.length > 0 ? t.eventos[0].nomeGestor : "Sistema VitaLink";
        mapaEventos["Solicitado"] = {
            dataHora: t.criadoEm,
            nomeGestor: primeiroGestor
        };
    }

    const ordemStatus = {
        Solicitado: 1,
        LeitoReservado: 2,
        EmTransito: 3,
        Admitido: 4
    };

    const nivelAtual = ordemStatus[t.status] || 1;
    const timelineEl = document.getElementById("trace-timeline");

    let stepsHtml = etapasBase
        .map((etapa, index) => {
            const nivelEtapa = index + 1;
            const concluida = t.status !== "Cancelado"
                ? nivelEtapa <= nivelAtual
                : Boolean(mapaEventos[etapa.chave]);

            const ev = mapaEventos[etapa.chave];
            const detalheTexto = concluida && ev
                ? `${formatarHoraCurta(ev.dataHora)} · ${ev.nomeGestor}`
                : "Pendente";

            return `
                <div class="trace-step ${concluida ? "done" : "pending"}">
                    <div class="trace-step-top">
                        <span class="trace-dot">${concluida ? "✓" : ""}</span>
                        <span class="trace-line"></span>
                    </div>
                    <strong>${etapa.titulo}</strong>
                    <span>${detalheTexto}</span>
                </div>`;
        })
        .join("");

    if (t.status === "Cancelado") {
        const evCancel = mapaEventos["Cancelado"];
        const textoCancel = evCancel
            ? `${formatarHoraCurta(evCancel.dataHora)} · ${evCancel.nomeGestor}`
            : "Cancelada";

        timelineEl.style.gridTemplateColumns = "repeat(5, 1fr)";
        stepsHtml += `
            <div class="trace-step canceled">
                <div class="trace-step-top">
                    <span class="trace-dot">×</span>
                </div>
                <strong>Cancelado</strong>
                <span>${textoCancel}</span>
            </div>`;
    } else {
        timelineEl.style.gridTemplateColumns = "repeat(4, 1fr)";
    }

    timelineEl.innerHTML = stepsHtml;
}

function abrirModalDetalhes() {
    const t = registrosBrutos.find((item) => item.idTransferencia === transferenciaSelecionadaId);
    if (!t) return;

    const estadoInfo = formatarEstado(t.status);
    document.getElementById("modal-codigo").textContent = t.codigoSolicitacao;
    document.getElementById("modal-paciente").textContent = `${t.paciente} · ${t.idade} anos`;

    document.getElementById("modal-conteudo").innerHTML = `
        <div><span>UNIDADE DE ORIGEM</span><strong>${t.upaOrigem}</strong></div>
        <div><span>HOSPITAL DE DESTINO</span><strong>${t.hospitalDestino || "Aguardando vaga"}</strong></div>
        <div><span>ESPECIALIDADE</span><strong>${t.especialidade}</strong></div>
        <div><span>TRIAGEM / SCORE</span><strong>${t.score}/100 (${t.risco})</strong></div>
        <div><span>SINAIS VITAIS</span><strong>SpO₂ ${t.saturacao}% · FC ${t.freqCardiaca} bpm · PAS ${t.pressao} mmHg</strong></div>
        <div><span>ESTADO ATUAL</span><strong>${estadoInfo.label}</strong></div>
    `;

    const logEl = document.getElementById("modal-log-lista");
    const eventos = t.eventos || [];

    if (eventos.length === 0) {
        logEl.innerHTML = `
            <div class="audit-log-row">
                <span>Solicitação criada</span>
                <strong>${formatarDataHoraCompleta(t.criadoEm)}</strong>
            </div>`;
    } else {
        logEl.innerHTML = eventos
            .map((ev) => {
                const novoLabel = formatarEstado(ev.statusNovo).label;
                const antigoLabel = ev.statusAntigo ? `${formatarEstado(ev.statusAntigo).label} → ` : "";
                return `
                    <div class="audit-log-row">
                        <div>
                            <strong>${antigoLabel}${novoLabel}</strong>
                            <span style="color: var(--text-muted); margin-left: 8px;">por ${ev.nomeGestor}</span>
                        </div>
                        <span>${formatarDataHoraCompleta(ev.dataHora)}</span>
                    </div>`;
            })
            .join("");
    }

    document.getElementById("modal-detalhes").hidden = false;
}

function fecharModal() {
    document.getElementById("modal-detalhes").hidden = true;
}

function formatarEstado(status) {
    switch (status) {
        case "LeitoReservado":
            return { label: "Leito reservado", classe: "status-pill-reserved" };
        case "EmTransito":
            return { label: "Em trânsito", classe: "status-pill-transit" };
        case "Admitido":
            return { label: "Admitido", classe: "status-pill-admitted" };
        case "Cancelado":
            return { label: "Cancelado", classe: "status-pill-canceled" };
        default:
            return { label: "Solicitado", classe: "status-pill-requested" };
    }
}

function formatarHoraCurta(isoString) {
    if (!isoString) return "--:--";
    const data = new Date(isoString);
    if (Number.isNaN(data.getTime())) return "--:--";

    const hoje = new Date();
    const mesmoDia =
        data.getDate() === hoje.getDate() &&
        data.getMonth() === hoje.getMonth() &&
        data.getFullYear() === hoje.getFullYear();

    const hora = data.toLocaleTimeString("pt-BR", { hour: "2-digit", minute: "2-digit" });
    if (mesmoDia) return hora;

    const diaMes = data.toLocaleDateString("pt-BR", { day: "2-digit", month: "2-digit" });
    return `${diaMes} ${hora}`;
}

function formatarDataHoraCompleta(isoString) {
    if (!isoString) return "--";
    const data = new Date(isoString);
    if (Number.isNaN(data.getTime())) return "--";
    return data.toLocaleString("pt-BR", {
        day: "2-digit",
        month: "2-digit",
        year: "numeric",
        hour: "2-digit",
        minute: "2-digit"
    });
}