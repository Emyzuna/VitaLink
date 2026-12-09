import { apiFetch } from "./api.js";

let usuarioLogado = null;
let hospitaisLista = [];
let hospitalAtualId = 0;
let hospitalAtualNome = "";
let leitosEditaveis = [];

document.addEventListener("DOMContentLoaded", async () => {
    configurarEventos();
    await carregarPerfilUsuario();
    await carregarHospitais();
});

async function carregarPerfilUsuario() {
    try {
        usuarioLogado = await apiFetch("/Auth/me");
        if (!usuarioLogado) return;

        document.getElementById("usuario-nome").textContent = usuarioLogado.nome || "Profissional";
        document.getElementById("usuario-perfil").textContent =
            usuarioLogado.perfil === "GestorHospital" ? "Gestor Hospitalar" : "Médico Regulador";
        document.getElementById("unidade-conectada").textContent =
            usuarioLogado.nomeUnidade || "Rede VitaLink";

        const hora = new Date().toLocaleTimeString("pt-BR", { hour: "2-digit", minute: "2-digit" });
        document.getElementById("sync-meta").textContent =
            `Última atualização: hoje, ${hora} · ${usuarioLogado.nome || "Gestor"}`;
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

    document.getElementById("select-hospital").addEventListener("change", async (e) => {
        hospitalAtualId = parseInt(e.target.value, 10);
        await carregarCapacidadeHospital(hospitalAtualId);
    });

    // Salvar capacidade em lote
    document.getElementById("btn-salvar-capacidade").addEventListener("click", salvarCapacidade);

    // Modal nova especialidade
    document.getElementById("btn-nova-especialidade").addEventListener("click", () => {
        document.getElementById("modal-erro").hidden = true;
        document.getElementById("modal-especialidade").hidden = false;
    });
    document.getElementById("btn-fechar-modal").addEventListener("click", fecharModalEspecialidade);
    document.getElementById("btn-cancelar-modal").addEventListener("click", fecharModalEspecialidade);
    document.getElementById("modal-especialidade").addEventListener("click", (e) => {
        if (e.target.id === "modal-especialidade") fecharModalEspecialidade();
    });

    document.getElementById("form-especialidade").addEventListener("submit", adicionarEspecialidade);
}

async function carregarHospitais() {
    try {
        hospitaisLista = await apiFetch("/Leito/hospitais") || [];
        const select = document.getElementById("select-hospital");

        if (hospitaisLista.length === 0) {
            select.innerHTML = `<option value="0">Nenhum hospital cadastrado</option>`;
            document.getElementById("tabela-leitos").innerHTML = `
                <tr><td colspan="6" class="empty-row">Cadastre um hospital na aba Unidades primeiro.</td></tr>`;
            return;
        }

        select.innerHTML = hospitaisLista
            .map((h) => `<option value="${h.idHospital}">${h.nomeHospital}</option>`)
            .join("");

        // Seleciona a unidade do usuário logado se ela for um hospital; senão pega o 1º hospital
        const matchUsuario = usuarioLogado && hospitaisLista.find((h) => h.idHospital === usuarioLogado.idUnidade);
        hospitalAtualId = matchUsuario ? matchUsuario.idHospital : hospitaisLista[0].idHospital;
        select.value = String(hospitalAtualId);

        await carregarCapacidadeHospital(hospitalAtualId);
    } catch (erro) {
        mostrarFeedback(`Erro ao listar hospitais: ${erro.message}`, "erro");
    }
}

async function carregarCapacidadeHospital(idHospital) {
    limparFeedback();
    try {
        const dados = await apiFetch(`/Leito?idHospital=${idHospital}`);
        hospitalAtualNome = dados.nomeHospital || "Hospital";
        leitosEditaveis = Array.isArray(dados.leitos) ? dados.leitos : [];

        document.getElementById("subtitulo-hospital").textContent =
            `Mantenha a capacidade do ${hospitalAtualNome} atualizada para toda a rede.`;

        renderizarTabelaLeitos();
        atualizarTotais();
    } catch (erro) {
        document.getElementById("tabela-leitos").innerHTML = `
            <tr><td colspan="6" class="empty-row">Erro ao carregar leitos: ${erro.message}</td></tr>`;
    }
}

function renderizarTabelaLeitos() {
    const tbody = document.getElementById("tabela-leitos");

    if (leitosEditaveis.length === 0) {
        tbody.innerHTML = `
            <tr>
                <td colspan="6" class="empty-row">
                    Este hospital ainda não possui especialidades cadastradas.
                    Clique em <strong>"+ Adicionar especialidade"</strong> acima para configurar os leitos.
                </td>
            </tr>`;
        return;
    }

    tbody.innerHTML = leitosEditaveis
        .map((item, idx) => {
            const ocupados = Math.max(0, item.total - item.disponiveis - item.reservados);
            const ocupacaoPct = item.total > 0 ? Math.round((ocupados / item.total) * 100) : 0;
            const resFormatado = String(item.reservados).padStart(2, "0");

            return `
                <tr data-index="${idx}">
                    <td class="spec-name-cell">${item.especialidade}</td>

                    <td class="col-center">
                        <div class="stepper-control">
                            <button type="button" class="stepper-btn btn-step" data-idx="${idx}" data-campo="total" data-delta="-1">−</button>
                            <span class="stepper-val">${item.total}</span>
                            <button type="button" class="stepper-btn btn-step" data-idx="${idx}" data-campo="total" data-delta="1">+</button>
                        </div>
                    </td>

                    <td class="col-center">
                        <div class="stepper-control">
                            <button type="button" class="stepper-btn btn-step" data-idx="${idx}" data-campo="disponiveis" data-delta="-1">−</button>
                            <span class="stepper-val">${item.disponiveis}</span>
                            <button type="button" class="stepper-btn btn-step" data-idx="${idx}" data-campo="disponiveis" data-delta="1">+</button>
                        </div>
                    </td>

                    <td class="col-center">
                        <span class="reserved-num">${resFormatado}</span>
                    </td>

                    <td class="col-center">
                        <span class="occupied-num">${ocupados}</span>
                    </td>

                    <td class="occupancy-cell">
                        <span class="occupancy-pct">${ocupacaoPct}%</span>
                        <div class="mini-progress-track">
                            <div class="mini-progress-fill" style="width: ${ocupacaoPct}%;"></div>
                        </div>
                    </td>
                </tr>`;
        })
        .join("");

    tbody.querySelectorAll(".btn-step").forEach((btn) => {
        btn.addEventListener("click", () => {
            const idx = parseInt(btn.dataset.idx, 10);
            const campo = btn.dataset.campo;
            const delta = parseInt(btn.dataset.delta, 10);
            alterarValorStepper(idx, campo, delta);
        });
    });
}

function alterarValorStepper(idx, campo, delta) {
    const item = leitosEditaveis[idx];
    if (!item) return;

    if (campo === "total") {
        const novoTotal = item.total + delta;
        // Total nunca pode ser menor que (disponíveis + reservados)
        if (novoTotal < item.disponiveis + item.reservados) return;
        item.total = novoTotal;
    } else if (campo === "disponiveis") {
        const novoDisp = item.disponiveis + delta;
        if (novoDisp < 0) return;
        if (novoDisp + item.reservados > item.total) return;
        item.disponiveis = novoDisp;
    }

    renderizarTabelaLeitos();
    atualizarTotais();
}

function atualizarTotais() {
    let somaTotal = 0;
    let somaDisp = 0;
    let somaRes = 0;
    let somaOcup = 0;

    leitosEditaveis.forEach((item) => {
        const ocup = Math.max(0, item.total - item.disponiveis - item.reservados);
        somaTotal += item.total;
        somaDisp += item.disponiveis;
        somaRes += item.reservados;
        somaOcup += ocup;
    });

    document.getElementById("total-geral").textContent = String(somaTotal).padStart(2, "0");
    document.getElementById("total-disponiveis").textContent = String(somaDisp).padStart(2, "0");
    document.getElementById("total-reservados").textContent = String(somaRes).padStart(2, "0");
    document.getElementById("total-ocupados").textContent = String(somaOcup).padStart(2, "0");
}

async function salvarCapacidade() {
    limparFeedback();
    if (leitosEditaveis.length === 0) return;

    const btn = document.getElementById("btn-salvar-capacidade");
    btn.disabled = true;
    btn.textContent = "Sincronizando capacidade...";

    const payload = {
        idHospital: hospitalAtualId,
        itens: leitosEditaveis.map((item) => ({
            idLeito: item.idLeito,
            total: item.total,
            disponiveis: item.disponiveis
        }))
    };

    try {
        await apiFetch("/Leito/capacidade", {
            method: "PUT",
            body: JSON.stringify(payload)
        });

        const hora = new Date().toLocaleTimeString("pt-BR", { hour: "2-digit", minute: "2-digit" });
        const nomeUser = usuarioLogado?.nome || "Gestor";
        document.getElementById("sync-meta").textContent =
            `Última atualização: hoje, ${hora} · ${nomeUser}`;

        mostrarFeedback("Capacidade atualizada e sincronizada com toda a rede!", "sucesso");
        await carregarCapacidadeHospital(hospitalAtualId);
    } catch (erro) {
        mostrarFeedback(erro.message || "Não foi possível salvar a capacidade.", "erro");
    } finally {
        btn.disabled = false;
        btn.textContent = "Salvar capacidade";
    }
}

function fecharModalEspecialidade() {
    document.getElementById("modal-especialidade").hidden = true;
}

async function adicionarEspecialidade(event) {
    event.preventDefault();
    const erroEl = document.getElementById("modal-erro");
    erroEl.hidden = true;

    const payload = {
        idHospital: hospitalAtualId,
        especialidade: document.getElementById("nova-especialidade").value,
        total: parseInt(document.getElementById("novo-total").value, 10),
        disponiveis: parseInt(document.getElementById("novo-disponiveis").value, 10)
    };

    const btn = document.getElementById("btn-salvar-especialidade");
    btn.disabled = true;
    btn.textContent = "Adicionando...";

    try {
        await apiFetch("/Leito", {
            method: "POST",
            body: JSON.stringify(payload)
        });

        fecharModalEspecialidade();
        mostrarFeedback(`Especialidade ${payload.especialidade} adicionada ao ${hospitalAtualNome}.`, "sucesso");
        await carregarCapacidadeHospital(hospitalAtualId);
    } catch (erro) {
        erroEl.textContent = erro.message || "Erro ao adicionar especialidade.";
        erroEl.hidden = false;
    } finally {
        btn.disabled = false;
        btn.textContent = "Adicionar especialidade";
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