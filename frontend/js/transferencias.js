import { apiFetch } from "./api.js";

let todasTransferencias = [];
let perfilUsuario = "GestorHospital";

document.addEventListener("DOMContentLoaded", async () => {
    configurarEventos();
    await carregarPerfilUsuario();
    await carregarTransferencias();
});

async function carregarPerfilUsuario() {
    try {
        const usuario = await apiFetch("/Auth/me");
        if (!usuario) return;

        perfilUsuario = usuario.perfil || "GestorHospital";
        document.getElementById("usuario-nome").textContent = usuario.nome || "Profissional";
        document.getElementById("unidade-conectada").textContent = usuario.nomeUnidade || "Unidade Conectada";

        const isUpa = perfilUsuario === "MedicoUPA";
        document.getElementById("usuario-perfil").textContent =
            isUpa ? "Médico Regulador" : "Gestor Hospitalar";
        document.getElementById("label-area").textContent =
            isUpa ? "ÁREA DA UPA" : "ÁREA DO HOSPITAL";

        // Ajusta itens de menu conforme perfil (sem Unidades)
        document.getElementById("nav-nova-solicitacao").hidden = !isUpa;
        document.getElementById("nav-gestao-leitos").hidden = isUpa;

        if (isUpa) {
            document.getElementById("breadcrumb-titulo").textContent = "Transferências enviadas";
            document.getElementById("page-titulo").textContent = "Transferências solicitadas";
            document.getElementById("page-subtitulo").textContent =
                "Acompanhe o status das reservas e a saída dos pacientes da UPA.";
        }
    } catch (erro) {
        console.error("Erro ao carregar perfil:", erro);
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

    document.getElementById("filtro-busca").addEventListener("input", aplicarFiltrosERenderizar);
    document.getElementById("filtro-estado").addEventListener("change", aplicarFiltrosERenderizar);
    document.getElementById("filtro-especialidade").addEventListener("change", aplicarFiltrosERenderizar);

    // Fechar modal
    document.getElementById("btn-fechar-modal").addEventListener("click", fecharModal);
    document.getElementById("modal-detalhes").addEventListener("click", (e) => {
        if (e.target.id === "modal-detalhes") fecharModal();
    });
}

async function carregarTransferencias() {
    try {
        const dados = await apiFetch("/Transferencia");
        todasTransferencias = Array.isArray(dados) ? dados : [];

        const hora = new Date().toLocaleTimeString("pt-BR", {
            hour: "2-digit",
            minute: "2-digit"
        });
        document.getElementById("hora-atualizacao").textContent = `Atualizado às ${hora}`;

        atualizarKpis();
        aplicarFiltrosERenderizar();
    } catch (erro) {
        document.getElementById("tabela-transferencias").innerHTML = `
            <tr><td colspan="6" class="empty-row">Erro ao carregar transferências: ${erro.message}</td></tr>`;
    }
}

function atualizarKpis() {
    const aguardandoSaida = todasTransferencias.filter((t) => t.status === "LeitoReservado").length;
    const emTransito = todasTransferencias.filter((t) => t.status === "EmTransito").length;
    const entradasPrevistas = aguardandoSaida + emTransito;

    document.getElementById("kpi-entradas").textContent = String(entradasPrevistas).padStart(2, "0");
    document.getElementById("kpi-aguardando").textContent = String(aguardandoSaida).padStart(2, "0");
    document.getElementById("kpi-transito").textContent = String(emTransito).padStart(2, "0");
}

function aplicarFiltrosERenderizar() {
    const termo = document.getElementById("filtro-busca").value.trim().toLowerCase();
    const estadoFiltro = document.getElementById("filtro-estado").value;
    const espFiltro = document.getElementById("filtro-especialidade").value;

    const filtradas = todasTransferencias.filter((t) => {
        // Por padrão ("Todos os estados"), mostra a fila ativa (exclui já admitidos/cancelados)
        if (estadoFiltro === "ATIVOS") {
            if (t.status === "Admitido" || t.status === "Cancelado") return false;
        } else if (t.status !== estadoFiltro) {
            return false;
        }

        if (espFiltro !== "TODAS" && t.especialidade !== espFiltro) {
            return false;
        }

        if (termo) {
            const matchPaciente = (t.paciente || "").toLowerCase().includes(termo);
            const matchCodigo = (t.codigoSolicitacao || "").toLowerCase().includes(termo);
            const matchOrigem = (t.upaOrigem || "").toLowerCase().includes(termo);
            if (!matchPaciente && !matchCodigo && !matchOrigem) return false;
        }

        return true;
    });

    const qtd = filtradas.length;
    document.getElementById("contador-resultados").textContent =
        qtd === 1 ? "1 resultado" : `${qtd} resultados`;

    document.getElementById("rodape-tabela").textContent =
        qtd === 1 ? "Exibindo 1 reserva ativa" : `Exibindo todas as ${qtd} reservas ativas`;

    renderizarTabela(filtradas);
}

function renderizarTabela(lista) {
    const tbody = document.getElementById("tabela-transferencias");

    if (lista.length === 0) {
        tbody.innerHTML = `
            <tr>
                <td colspan="6" class="empty-row">Nenhuma transferência encontrada para os filtros selecionados.</td>
            </tr>`;
        return;
    }

    tbody.innerHTML = lista
        .map((t) => {
            const riscoInfo = formatarRisco(t.score);
            const estadoInfo = formatarEstado(t.status);

            const botaoAcao = t.status === "EmTransito"
                ? `<button type="button" class="btn-table-primary btn-admitir" data-id="${t.idTransferencia}">
                       Admitir paciente
                   </button>`
                : `<button type="button" class="btn-table-outline btn-detalhes" data-id="${t.idTransferencia}">
                       Ver detalhes →
                   </button>`;

            return `
                <tr>
                    <td class="patient-cell">
                        <strong>${t.paciente} · ${t.idade} anos</strong>
                        <span>${t.codigoSolicitacao}</span>
                    </td>
                    <td>${t.upaOrigem}</td>
                    <td>${t.especialidade}</td>
                    <td>
                        <span class="risk-pill ${riscoInfo.classe}">${t.score} · ${riscoInfo.label}</span>
                    </td>
                    <td>
                        <span class="status-pill ${estadoInfo.classe}">${estadoInfo.label}</span>
                    </td>
                    <td class="col-action">${botaoAcao}</td>
                </tr>`;
        })
        .join("");

    tbody.querySelectorAll(".btn-detalhes").forEach((btn) => {
        btn.addEventListener("click", () => {
            const id = parseInt(btn.dataset.id, 10);
            const item = todasTransferencias.find((t) => t.idTransferencia === id);
            if (item) abrirModalDetalhes(item);
        });
    });

    tbody.querySelectorAll(".btn-admitir").forEach((btn) => {
        btn.addEventListener("click", async () => {
            const id = parseInt(btn.dataset.id, 10);
            btn.disabled = true;
            btn.textContent = "Admitindo...";
            await alterarStatusTransferencia(id, "Admitido");
        });
    });
}

function abrirModalDetalhes(t) {
    const riscoInfo = formatarRisco(t.score);
    const estadoInfo = formatarEstado(t.status);

    document.getElementById("modal-codigo").textContent = t.codigoSolicitacao;
    document.getElementById("modal-paciente").textContent = `${t.paciente} · ${t.idade} anos`;

    document.getElementById("modal-conteudo").innerHTML = `
        <div><span>UNIDADE DE ORIGEM</span><strong>${t.upaOrigem}</strong></div>
        <div><span>HOSPITAL DE DESTINO</span><strong>${t.hospitalDestino || "Aguardando definição"}</strong></div>
        <div><span>ESPECIALIDADE</span><strong>${t.especialidade}</strong></div>
        <div><span>CLASSIFICAÇÃO DE RISCO</span><strong>${t.score}/100 (${riscoInfo.label})</strong></div>
        <div><span>SINAIS VITAIS</span><strong>SpO₂ ${t.saturacao}% · FC ${t.freqCardiaca} bpm · PAS ${t.pressao} mmHg</strong></div>
        <div><span>ESTADO ATUAL</span><strong>${estadoInfo.label}</strong></div>
    `;

    const acoesEl = document.getElementById("modal-acoes");
    let botoesHtml = `<button type="button" class="btn-secondary" id="modal-btn-fechar">Fechar</button>`;

    if (t.status === "LeitoReservado") {
        botoesHtml += `
            <button type="button" class="btn-secondary" id="modal-btn-cancelar">Cancelar reserva</button>
            <button type="button" class="btn-primary" id="modal-btn-transito">Confirmar saída (Em trânsito) →</button>`;
    } else if (t.status === "EmTransito") {
        botoesHtml += `
            <button type="button" class="btn-primary" id="modal-btn-admitir">Admitir paciente</button>`;
    }

    acoesEl.innerHTML = botoesHtml;

    document.getElementById("modal-btn-fechar").addEventListener("click", fecharModal);

    const btnTransito = document.getElementById("modal-btn-transito");
    if (btnTransito) {
        btnTransito.addEventListener("click", async () => {
            fecharModal();
            await alterarStatusTransferencia(t.idTransferencia, "EmTransito");
        });
    }

    const btnAdmitir = document.getElementById("modal-btn-admitir");
    if (btnAdmitir) {
        btnAdmitir.addEventListener("click", async () => {
            fecharModal();
            await alterarStatusTransferencia(t.idTransferencia, "Admitido");
        });
    }

    const btnCancelar = document.getElementById("modal-btn-cancelar");
    if (btnCancelar) {
        btnCancelar.addEventListener("click", async () => {
            fecharModal();
            await alterarStatusTransferencia(t.idTransferencia, "Cancelado");
        });
    }

    document.getElementById("modal-detalhes").hidden = false;
}

function fecharModal() {
    document.getElementById("modal-detalhes").hidden = true;
}

async function alterarStatusTransferencia(id, novoStatus) {
    limparFeedback();
    try {
        await apiFetch(`/Transferencia/${id}/status`, {
            method: "PUT",
            body: JSON.stringify({ novoStatus })
        });

        const msgMap = {
            EmTransito: "Paciente marcado como Em trânsito.",
            Admitido: "Admissão hospitalar registrada com sucesso!",
            Cancelado: "Reserva cancelada e vaga devolvida ao hospital."
        };
        mostrarFeedback(msgMap[novoStatus] || "Status atualizado com sucesso.", "sucesso");
        await carregarTransferencias();
    } catch (erro) {
        mostrarFeedback(erro.message || "Não foi possível atualizar o status.", "erro");
    }
}

function formatarRisco(score) {
    if (score >= 75) return { label: "Alto", classe: "risk-pill-high" };
    if (score >= 50) return { label: "Moderado", classe: "risk-pill-medium" };
    return { label: "Baixo", classe: "risk-pill-low" };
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
            return { label: "Aguardando leito", classe: "status-pill-pending" };
    }
}

function mostrarFeedback(texto, tipo) {
    const box = document.getElementById("feedback-box");
    box.textContent = texto;
    box.className = `feedback-banner ${tipo}`;
    box.hidden = false;
}

function limparFeedback() {
    document.getElementById("feedback-box").hidden = true;
}