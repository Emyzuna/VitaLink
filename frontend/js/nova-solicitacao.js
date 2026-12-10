import { apiFetch } from "./api.js";

let leitosDisponiveis = [];
let leitoSelecionado = null;
let nomeUnidadeLogada = "UPA Conectada";
let horaInicioSolicitacao = "";

document.addEventListener("DOMContentLoaded", async () => {
    const agora = new Date();
    horaInicioSolicitacao = agora.toLocaleTimeString("pt-BR", {
        hour: "2-digit",
        minute: "2-digit"
    });
    document.getElementById("hora-sinais").textContent =
        `Registrados às ${horaInicioSolicitacao} · Confirme os valores antes de continuar.`;

    configurarEventos();
    await carregarUnidadeUsuario();
});

async function carregarUnidadeUsuario() {
    try {
        const usuario = await apiFetch("/Auth/me");
        if (!usuario) return;

        document.getElementById("usuario-nome").textContent = usuario.nome || "Profissional";
        document.getElementById("usuario-perfil").textContent =
            usuario.perfil === "GestorHospital" ? "Gestor Hospitalar" : "Médico Regulador";

        nomeUnidadeLogada = usuario.nomeUnidade || "UPA Conectada";
        document.getElementById("unidade-conectada").textContent = nomeUnidadeLogada;
        document.getElementById("card-unidade-nome").textContent = nomeUnidadeLogada;
        document.getElementById("card-unidade-resp").textContent =
            `Responsável: ${usuario.nome || "Plantonista"}`;
    } catch (erro) {
        console.error("Erro ao carregar unidade:", erro);
    }
}

function configurarEventos() {
    // Logout
    document.getElementById("btn-sair").addEventListener("click", async () => {
        try {
            await apiFetch("/Auth/logout", { method: "POST" });
        } finally {
            window.location.href = "index.html";
        }
    });

    // Cálculo de gravidade em tempo real ao digitar sinais vitais
    ["saturacao", "freqCardiaca", "pressao"].forEach((id) => {
        document.getElementById(id).addEventListener("input", atualizarPreviaRisco);
    });

    // Etapa 1 -> Etapa 2
    document.getElementById("btn-buscar-vagas").addEventListener("click", async () => {
        if (!validarEtapa1()) return;
        preencherFaixaPacienteEtapa2();
        mostrarEtapa(2);
        await buscarHospitaisCompativeis();
    });

    // Voltar Etapa 2 -> 1 (botão inferior e link "Editar dados clínicos")
    document.getElementById("btn-voltar-1").addEventListener("click", () => mostrarEtapa(1));
    document.getElementById("btn-editar-dados").addEventListener("click", () => mostrarEtapa(1));

    // Avançar Etapa 2 -> 3 com o hospital selecionado
    document.getElementById("btn-reservar-selecionado").addEventListener("click", () => {
        if (!leitoSelecionado) {
            mostrarFeedback("Selecione um hospital com vaga disponível ou envie para a fila sem reserva.", "erro");
            return;
        }
        limparFeedback();
        preencherResumoConfirmacao();
        mostrarEtapa(3);
    });

    // Avançar sem reserva de leito -> Etapa 3
    document.getElementById("btn-sem-reserva").addEventListener("click", () => {
        limparFeedback();
        leitoSelecionado = null;
        preencherResumoConfirmacao();
        mostrarEtapa(3);
    });

    // Voltar Etapa 3 -> 2
    document.getElementById("btn-voltar-2").addEventListener("click", () => mostrarEtapa(2));

    // Confirmar envio final -> POST /api/Transferencia
    document.getElementById("btn-confirmar-envio").addEventListener("click", enviarSolicitacao);
}

function calcularTriagemLocal(saturacao, freqCardiaca, pressao) {
    let pontosSat = 0;
    let pontosFc = 0;
    let pontosPas = 0;

    // 1. Saturação de O₂ (Normal: >= 95% | Moderado: 90% | Crítico: <= 85%)
    if (!Number.isNaN(saturacao)) {
        if (saturacao <= 85) {
            pontosSat = 100;
        } else if (saturacao < 95) {
            pontosSat = Math.round(((95 - saturacao) / (95 - 85)) * 100);
        }
    }

    if (!Number.isNaN(freqCardiaca)) {
        if (freqCardiaca <= 40 || freqCardiaca >= 150) {
            pontosFc = 100;
        } else if (freqCardiaca < 60) {
            pontosFc = Math.round(((60 - freqCardiaca) / (60 - 40)) * 100);
        } else if (freqCardiaca > 100) {
            pontosFc = Math.round(((freqCardiaca - 100) / (150 - 100)) * 100);
        }
    }

    if (!Number.isNaN(pressao)) {
        if (pressao <= 75 || pressao >= 220) {
            pontosPas = 100;
        } else if (pressao < 100) {
            pontosPas = Math.round(((100 - pressao) / (100 - 75)) * 100);
        } else if (pressao > 140) {
            pontosPas = Math.round(((pressao - 140) / (220 - 140)) * 100);
        }
    }

    return Math.min(pontosSat + pontosFc + pontosPas, 100);
}
function obterClassificacaoRisco(score) {
    if (score >= 75) return { label: "Alto risco", classe: "risk-pill-high", cor: "#b84228" };
    if (score >= 50) return { label: "Risco moderado", classe: "risk-pill-medium", cor: "#c26a19" };
    return { label: "Baixo risco", classe: "risk-pill-low", cor: "#247870" };
}

function atualizarPreviaRisco() {
    const sat = parseInt(document.getElementById("saturacao").value, 10);
    const fc = parseInt(document.getElementById("freqCardiaca").value, 10);
    const pa = parseInt(document.getElementById("pressao").value, 10);

    const score = calcularTriagemLocal(sat, fc, pa);
    const scoreEl = document.getElementById("score-valor");
    const barraEl = document.getElementById("score-barra");
    const badgeEl = document.getElementById("risk-badge");

    scoreEl.textContent = score;
    barraEl.style.width = `${score}%`;

    if (!Number.isNaN(sat) || !Number.isNaN(fc) || !Number.isNaN(pa)) {
        const info = obterClassificacaoRisco(score);
        badgeEl.className = `risk-pill ${info.classe}`;
        badgeEl.textContent = info.label;
        scoreEl.style.color = info.cor;
        barraEl.style.backgroundColor = info.cor;
    } else {
        badgeEl.className = "risk-pill risk-pill-neutral";
        badgeEl.textContent = "Aguardando sinais";
    }
}

function validarEtapa1() {
    limparFeedback();
    const paciente = document.getElementById("paciente").value.trim();
    const idade = parseInt(document.getElementById("idade").value, 10);
    const prontuario = document.getElementById("prontuario").value.trim();
    const sat = parseInt(document.getElementById("saturacao").value, 10);
    const fc = parseInt(document.getElementById("freqCardiaca").value, 10);
    const pa = parseInt(document.getElementById("pressao").value, 10);

    if (!paciente || Number.isNaN(idade) || !prontuario || Number.isNaN(sat) || Number.isNaN(fc) || Number.isNaN(pa)) {
        mostrarFeedback("Preencha todos os campos obrigatórios (*) antes de buscar vagas.", "erro");
        return false;
    }
    return true;
}

function preencherFaixaPacienteEtapa2() {
    const paciente = document.getElementById("paciente").value.trim().toUpperCase();
    const idade = document.getElementById("idade").value;
    const prontuario = document.getElementById("prontuario").value.trim().toUpperCase();
    const especialidade = document.getElementById("especialidade").value;
    const score = parseInt(document.getElementById("score-valor").textContent, 10);
    const risco = obterClassificacaoRisco(score);

    document.getElementById("ps-nome-idade").textContent = `${paciente} · ${idade} ANOS`;
    document.getElementById("ps-prontuario-upa").textContent = `${prontuario} · ${nomeUnidadeLogada}`;

    const badge = document.getElementById("ps-risco-badge");
    badge.className = `risk-pill ${risco.classe}`;
    badge.textContent = `${score} · ${risco.label}`;

    document.getElementById("ps-especialidade").textContent = especialidade;
    document.getElementById("ps-hora-solicitado").textContent = `Solicitado às ${horaInicioSolicitacao}`;
    document.getElementById("criterio-especialidade").textContent = especialidade;
}

async function buscarHospitaisCompativeis() {
    const especialidade = document.getElementById("especialidade").value;
    const container = document.getElementById("lista-hospitais");
    const btnReservar = document.getElementById("btn-reservar-selecionado");

    const horaConsulta = new Date().toLocaleTimeString("pt-BR", {
        hour: "2-digit",
        minute: "2-digit"
    });
    document.getElementById("hora-consulta-vagas").textContent = `Consulta atualizada às ${horaConsulta}`;
    container.innerHTML = `<p class="empty-row">Consultando disponibilidade na rede...</p>`;

    try {
        leitosDisponiveis = await apiFetch(
            `/Transferencia/leitos-disponiveis?especialidade=${encodeURIComponent(especialidade)}`
        ) || [];

        const qtd = leitosDisponiveis.length;
        document.getElementById("titulo-qtd-hospitais").textContent =
            qtd === 1 ? "1 hospital compatível" : `${qtd} hospitais compatíveis`;

        if (qtd === 0) {
            leitoSelecionado = null;
            atualizarCardHospitalSelecionado(null);
            btnReservar.disabled = true;
            container.innerHTML = `
                <div class="form-card">
                    <p class="empty-row">
                        Nenhum leito disponível encontrado para <strong>${especialidade}</strong> no momento.
                        Você pode enviar a solicitação para a fila de regulação clicando em <em>"Enviar para fila sem reserva imediata"</em>.
                    </p>
                </div>`;
            return;
        }

        btnReservar.disabled = false;
        // Seleciona automaticamente o 1º colocado (maior disponibilidade)
        leitoSelecionado = leitosDisponiveis[0];
        renderizarCardsHospitais();
        atualizarCardHospitalSelecionado(leitoSelecionado);
    } catch (erro) {
        container.innerHTML = `<p class="empty-row">Erro ao consultar vagas: ${erro.message}</p>`;
    }
}

function renderizarCardsHospitais() {
    const container = document.getElementById("lista-hospitais");

    container.innerHTML = leitosDisponiveis
        .map((item, index) => {
            const posicao = `${index + 1}º`;
            const selecionado = leitoSelecionado && leitoSelecionado.idLeito === item.idLeito;
            const vagasFormatadas = String(item.disponiveis).padStart(2, "0");
            const subtitulo = item.cidade
                ? `Unidade hospitalar · ${item.cidade}`
                : `Referência em ${item.especialidade}`;
            const tagCompatibilidade = index === 0
                ? "Maior disponibilidade compatível"
                : "Especialidade e leitos compatíveis";

            return `
                <div class="ranked-card ${selecionado ? "selected" : ""}" data-id-leito="${item.idLeito}">
                    <div class="ranked-card-left">
                        <span class="rank-badge">${posicao}</span>
                        <div>
                            <div class="ranked-info-top">
                                <h3>${item.nomeHospital}</h3>
                                ${index === 0 ? `<span class="badge-recomendado">RECOMENDADO</span>` : ""}
                            </div>
                            <p class="ranked-subtitle">${subtitulo}</p>
                            <span class="ranked-tag">${tagCompatibilidade}</span>
                        </div>
                    </div>

                    <div class="ranked-card-right">
                        <div class="beds-count-box">
                            <strong>${vagasFormatadas}</strong>
                            <span>${item.disponiveis === 1 ? "leito livre" : "leitos livres"}</span>
                        </div>
                        <span class="radio-circle" aria-hidden="true"></span>
                    </div>
                </div>`;
        })
        .join("");

    container.querySelectorAll(".ranked-card").forEach((card) => {
        card.addEventListener("click", () => {
            const idLeito = parseInt(card.dataset.idLeito, 10);
            leitoSelecionado = leitosDisponiveis.find((l) => l.idLeito === idLeito) || null;
            renderizarCardsHospitais();
            atualizarCardHospitalSelecionado(leitoSelecionado);
        });
    });
}

function atualizarCardHospitalSelecionado(leito) {
    const nomeEl = document.getElementById("sel-hospital-nome");
    const specEl = document.getElementById("sel-hospital-spec");

    if (!leito) {
        nomeEl.textContent = "Nenhum hospital disponível";
        specEl.textContent = "Envio direto para fila de regulação";
        return;
    }

    nomeEl.textContent = leito.nomeHospital;
    specEl.textContent = `${leito.especialidade} · 1 leito`;
}

function preencherResumoConfirmacao() {
    const paciente = document.getElementById("paciente").value.trim();
    const idade = document.getElementById("idade").value;
    const prontuario = document.getElementById("prontuario").value.trim();
    const especialidade = document.getElementById("especialidade").value;
    const sat = document.getElementById("saturacao").value;
    const fc = document.getElementById("freqCardiaca").value;
    const pa = document.getElementById("pressao").value;
    const score = document.getElementById("score-valor").textContent;
    const riscoTexto = document.getElementById("risk-badge").textContent;

    const destinoTexto = leitoSelecionado
        ? `${leitoSelecionado.nomeHospital} (Reserva imediata)`
        : "Fila de regulação (Aguardando vaga)";

    document.getElementById("resumo-confirmacao").innerHTML = `
        <div><span>PACIENTE</span><strong>${paciente} · ${idade} anos</strong></div>
        <div><span>PRONTUÁRIO</span><strong>${prontuario}</strong></div>
        <div><span>ESPECIALIDADE</span><strong>${especialidade}</strong></div>
        <div><span>TRIAGEM CALCULADA</span><strong>${score}/100 (${riscoTexto})</strong></div>
        <div><span>SINAIS VITAIS</span><strong>SpO₂ ${sat}% · FC ${fc} bpm · PAS ${pa} mmHg</strong></div>
        <div><span>DESTINO / RESERVA</span><strong>${destinoTexto}</strong></div>
    `;
}

async function enviarSolicitacao() {
    const btn = document.getElementById("btn-confirmar-envio");
    btn.disabled = true;
    btn.textContent = "Reservando e enviando...";
    limparFeedback();

    const payload = {
        idLeito: leitoSelecionado ? leitoSelecionado.idLeito : null,
        paciente: document.getElementById("paciente").value.trim(),
        idade: parseInt(document.getElementById("idade").value, 10),
        prontuario: document.getElementById("prontuario").value.trim(),
        especialidade: document.getElementById("especialidade").value,
        saturacao: parseInt(document.getElementById("saturacao").value, 10),
        freqCardiaca: parseInt(document.getElementById("freqCardiaca").value, 10),
        pressao: parseInt(document.getElementById("pressao").value, 10),
        resumoClinico: document.getElementById("resumo-clinico").value.trim()
    };

    try {
        const resposta = await apiFetch("/Transferencia", {
            method: "POST",
            body: JSON.stringify(payload)
        });

        mostrarFeedback(
            `Solicitação ${resposta.codigoSolicitacao} registrada com sucesso! Redirecionando para o painel...`,
            "sucesso"
        );

        setTimeout(() => {
            window.location.href = "dashboard.html";
        }, 1400);
    } catch (erro) {
        mostrarFeedback(erro.message || "Não foi possível enviar a solicitação.", "erro");
        btn.disabled = false;
        btn.innerHTML = "Confirmar reserva e enviar →";
    }
}

function mostrarEtapa(numero) {
    [1, 2, 3].forEach((n) => {
        document.getElementById(`etapa-${n}`).hidden = n !== numero;
        const ind = document.getElementById(`step-ind-${n}`);
        const numSpan = document.getElementById(`step-num-${n}`);
        ind.classList.remove("active", "done");

        if (n < numero) {
            ind.classList.add("done");
            numSpan.textContent = "✓";
        } else {
            numSpan.textContent = String(n);
            if (n === numero) ind.classList.add("active");
        }
    });

    // Atualiza cabeçalho e breadcrumb conforme o wireframe de cada etapa
    const titleEl = document.getElementById("page-title");
    const subEl = document.getElementById("page-subtitle");
    const breadEl = document.getElementById("breadcrumb-atual");
    const draftBadge = document.getElementById("badge-status-rascunho");

    if (numero === 1) {
        titleEl.textContent = "Nova solicitação de transferência";
        subEl.textContent = "Informe os dados clínicos para encontrar um leito compatível.";
        breadEl.textContent = "Nova solicitação";
        draftBadge.hidden = false;
    } else if (numero === 2) {
        titleEl.textContent = "Encontre o leito certo";
        subEl.textContent = "Hospitais ranqueados por compatibilidade e disponibilidade.";
        breadEl.textContent = "Hospitais compatíveis";
        draftBadge.hidden = true;
    } else {
        titleEl.textContent = "Reserva do leito";
        subEl.textContent = "Confirme os dados clínicos e a reserva da vaga na rede.";
        breadEl.textContent = "Reserva do leito";
        draftBadge.hidden = true;
    }
}

function mostrarFeedback(texto, tipo) {
    const box = document.getElementById("feedback-box");
    box.textContent = texto;
    box.className = `feedback-banner ${tipo}`;
    box.hidden = false;
}

function limparFeedback() {
    const box = document.getElementById("feedback-box");
    box.hidden = true;
}