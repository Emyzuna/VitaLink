import { apiFetch } from "./api.js";

let todasUnidades = [];
let idParaExcluir = null;

document.addEventListener("DOMContentLoaded", async () => {
    configurarEventos();
    await carregarPerfilUsuario();
    await carregarUnidades();
});

async function carregarPerfilUsuario() {
    try {
        const usuario = await apiFetch("/Auth/me");
        if (!usuario) return;

        document.getElementById("usuario-nome").textContent = usuario.nome || "Profissional";
        document.getElementById("usuario-perfil").textContent =
            usuario.perfil === "GestorHospital" ? "Gestor Hospitalar" : "Médico Regulador";
        document.getElementById("unidade-conectada").textContent =
            usuario.nomeUnidade || "Rede VitaLink";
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
    document.getElementById("filtro-tipo").addEventListener("change", aplicarFiltrosERenderizar);

    // Modal criar / editar
    document.getElementById("btn-nova-unidade").addEventListener("click", () => abrirModalUnidade(null));
    document.getElementById("btn-fechar-modal").addEventListener("click", fecharModalUnidade);
    document.getElementById("btn-cancelar-modal").addEventListener("click", fecharModalUnidade);
    document.getElementById("modal-unidade").addEventListener("click", (e) => {
        if (e.target.id === "modal-unidade") fecharModalUnidade();
    });

    document.getElementById("form-unidade").addEventListener("submit", salvarUnidade);

    // Modal excluir
    document.getElementById("btn-fechar-excluir").addEventListener("click", fecharModalExcluir);
    document.getElementById("btn-cancelar-excluir").addEventListener("click", fecharModalExcluir);
    document.getElementById("modal-excluir").addEventListener("click", (e) => {
        if (e.target.id === "modal-excluir") fecharModalExcluir();
    });
    document.getElementById("btn-confirmar-excluir").addEventListener("click", confirmarExclusao);
}

async function carregarUnidades() {
    try {
        const dados = await apiFetch("/UnidadeSaude");
        todasUnidades = Array.isArray(dados) ? dados : [];
        atualizarKpis();
        aplicarFiltrosERenderizar();
    } catch (erro) {
        document.getElementById("tabela-unidades").innerHTML = `
            <tr><td colspan="5" class="empty-row">Erro ao carregar unidades: ${erro.message}</td></tr>`;
    }
}

function atualizarKpis() {
    const total = todasUnidades.length;
    const upas = todasUnidades.filter((u) => u.tipo === "UPA").length;
    const hospitais = todasUnidades.filter((u) => u.tipo === "HOSPITAL").length;

    document.getElementById("kpi-total-unidades").textContent = String(total).padStart(2, "0");
    document.getElementById("kpi-total-upas").textContent = String(upas).padStart(2, "0");
    document.getElementById("kpi-total-hospitais").textContent = String(hospitais).padStart(2, "0");
}

function aplicarFiltrosERenderizar() {
    const termo = document.getElementById("filtro-busca").value.trim().toLowerCase();
    const tipoFiltro = document.getElementById("filtro-tipo").value;

    const filtradas = todasUnidades.filter((u) => {
        if (tipoFiltro !== "TODOS" && u.tipo !== tipoFiltro) return false;

        if (termo) {
            const matchNome = (u.nomeUnidade || "").toLowerCase().includes(termo);
            const matchCidade = (u.cidade || "").toLowerCase().includes(termo);
            if (!matchNome && !matchCidade) return false;
        }
        return true;
    });

    const qtd = filtradas.length;
    document.getElementById("contador-resultados").textContent =
        qtd === 1 ? "1 resultado" : `${qtd} resultados`;
    document.getElementById("rodape-tabela").textContent =
        qtd === 1 ? "Exibindo 1 unidade cadastrada" : `Exibindo ${qtd} unidades cadastradas`;

    renderizarTabela(filtradas);
}

function renderizarTabela(lista) {
    const tbody = document.getElementById("tabela-unidades");

    if (lista.length === 0) {
        tbody.innerHTML = `
            <tr>
                <td colspan="5" class="empty-row">Nenhuma unidade encontrada para os filtros aplicados.</td>
            </tr>`;
        return;
    }

    tbody.innerHTML = lista
        .map((u) => {
            const isHospital = u.tipo === "HOSPITAL";
            const badgeTipo = isHospital
                ? `<span class="unit-type-badge unit-type-hospital">Hospital</span>`
                : `<span class="unit-type-badge unit-type-upa">UPA</span>`;

            let capacidadeHtml = `<span class="capacity-sub">Unidade solicitante · Triagem</span>`;
            if (isHospital) {
                const pct = u.leitosTotal > 0 ? Math.round((u.leitosDisponiveis / u.leitosTotal) * 100) : 0;
                capacidadeHtml = `
                    <div class="capacity-cell">
                        <span class="capacity-label">${u.leitosDisponiveis} livres / ${u.leitosTotal} totais</span>
                        <div class="mini-progress-track">
                            <div class="mini-progress-fill" style="width: ${pct}%;"></div>
                        </div>
                    </div>`;
            }

            const fluxoTexto = u.transferenciasAtivas > 0
                ? `${u.transferenciasAtivas} ${u.transferenciasAtivas === 1 ? "transferência ativa" : "transferências ativas"}`
                : `<span class="capacity-sub">Sem pendências</span>`;

            return `
                <tr>
                    <td class="patient-cell">
                        <strong>${u.nomeUnidade}</strong>
                        <span>${u.cidade || "Cidade não informada"}</span>
                    </td>
                    <td>${badgeTipo}</td>
                    <td>${capacidadeHtml}</td>
                    <td>${fluxoTexto}</td>
                    <td class="col-action-wide">
                        <div class="table-actions-group">
                            <button type="button" class="btn-table-sm btn-editar" data-id="${u.idUnidade}">
                                Editar
                            </button>
                            <button type="button" class="btn-table-danger btn-excluir" data-id="${u.idUnidade}">
                                Excluir
                            </button>
                        </div>
                    </td>
                </tr>`;
        })
        .join("");

    tbody.querySelectorAll(".btn-editar").forEach((btn) => {
        btn.addEventListener("click", () => {
            const id = parseInt(btn.dataset.id, 10);
            const unidade = todasUnidades.find((u) => u.idUnidade === id);
            if (unidade) abrirModalUnidade(unidade);
        });
    });

    tbody.querySelectorAll(".btn-excluir").forEach((btn) => {
        btn.addEventListener("click", () => {
            const id = parseInt(btn.dataset.id, 10);
            const unidade = todasUnidades.find((u) => u.idUnidade === id);
            if (unidade) abrirModalExcluir(unidade);
        });
    });
}

function abrirModalUnidade(unidade) {
    const erroEl = document.getElementById("modal-erro");
    erroEl.hidden = true;

    if (unidade) {
        document.getElementById("modal-unidade-kicker").textContent = "EDIÇÃO DE UNIDADE";
        document.getElementById("modal-unidade-titulo").textContent = "Editar unidade de saúde";
        document.getElementById("unidade-id").value = unidade.idUnidade;
        document.getElementById("unidade-nome").value = unidade.nomeUnidade;
        document.getElementById("unidade-tipo").value = unidade.tipo;
        document.getElementById("unidade-cidade").value = unidade.cidade;
    } else {
        document.getElementById("modal-unidade-kicker").textContent = "CADASTRO NA REDE";
        document.getElementById("modal-unidade-titulo").textContent = "Nova unidade de saúde";
        document.getElementById("unidade-id").value = "";
        document.getElementById("unidade-nome").value = "";
        document.getElementById("unidade-tipo").value = "HOSPITAL";
        document.getElementById("unidade-cidade").value = "";
    }

    document.getElementById("modal-unidade").hidden = false;
}

function fecharModalUnidade() {
    document.getElementById("modal-unidade").hidden = true;
}

async function salvarUnidade(event) {
    event.preventDefault();
    const erroEl = document.getElementById("modal-erro");
    erroEl.hidden = true;

    const id = document.getElementById("unidade-id").value;
    const payload = {
        nomeUnidade: document.getElementById("unidade-nome").value.trim(),
        tipo: document.getElementById("unidade-tipo").value,
        cidade: document.getElementById("unidade-cidade").value.trim()
    };

    const btnSalvar = document.getElementById("btn-salvar-unidade");
    btnSalvar.disabled = true;
    btnSalvar.textContent = "Salvando...";

    try {
        if (id) {
            await apiFetch(`/UnidadeSaude/${id}`, {
                method: "PUT",
                body: JSON.stringify(payload)
            });
            mostrarFeedback("Unidade atualizada com sucesso.", "sucesso");
        } else {
            await apiFetch("/UnidadeSaude", {
                method: "POST",
                body: JSON.stringify(payload)
            });
            mostrarFeedback("Nova unidade cadastrada na rede.", "sucesso");
        }

        fecharModalUnidade();
        await carregarUnidades();
    } catch (erro) {
        erroEl.textContent = erro.message || "Erro ao salvar unidade.";
        erroEl.hidden = false;
    } finally {
        btnSalvar.disabled = false;
        btnSalvar.textContent = "Salvar unidade";
    }
}

function abrirModalExcluir(unidade) {
    idParaExcluir = unidade.idUnidade;
    document.getElementById("excluir-nome-unidade").textContent = unidade.nomeUnidade;
    document.getElementById("modal-excluir").hidden = false;
}

function fecharModalExcluir() {
    idParaExcluir = null;
    document.getElementById("modal-excluir").hidden = true;
}

async function confirmarExclusao() {
    if (!idParaExcluir) return;
    const btn = document.getElementById("btn-confirmar-excluir");
    btn.disabled = true;
    btn.textContent = "Excluindo...";

    try {
        await apiFetch(`/UnidadeSaude/${idParaExcluir}`, { method: "DELETE" });
        fecharModalExcluir();
        mostrarFeedback("Unidade removida da rede.", "sucesso");
        await carregarUnidades();
    } catch (erro) {
        fecharModalExcluir();
        mostrarFeedback(erro.message || "Não foi possível excluir a unidade.", "erro");
    } finally {
        btn.disabled = false;
        btn.textContent = "Excluir unidade";
    }
}

function mostrarFeedback(texto, tipo) {
    const box = document.getElementById("feedback-box");
    box.textContent = texto;
    box.className = `feedback-banner ${tipo}`;
    box.hidden = false;
}