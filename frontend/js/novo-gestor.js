import { apiFetch } from "./api.js";

document.addEventListener("DOMContentLoaded", async () => {
    // Identifica se o usuário está na tela novo-gestor.html ou em outra tela (como historico.html)
    const isPaginaNovoGestor = Boolean(document.getElementById("btn-salvar-gestor"));

    try {
        const usuario = await apiFetch("/Auth/me");
        if (!usuario) return;

        // 1. Em QUALQUER página: mostra o link "Novo gestor" só se o perfil for Admin
        const navNovoGestor = document.getElementById("nav-novo-gestor");
        if (navNovoGestor) {
            navNovoGestor.hidden = usuario.perfil !== "Admin";
        }

        const navGerenciar = document.getElementById("nav-gerenciar-gestores");
        if (navGerenciar) {
            navGerenciar.hidden = usuario.perfil !== "Admin";
        }

        // 2. Se estiver no historico.html (ou outra página), encerra aqui sem redirecionar
        if (!isPaginaNovoGestor) return;

        // 3. Daqui para baixo só roda dentro de novo-gestor.html
        if (usuario.perfil !== "Admin") {
            window.location.href = "dashboard.html";
            return;
        }

        document.getElementById("usuario-nome").textContent = usuario.nome || "Administrador";
        document.getElementById("usuario-perfil").textContent = "Administrador";
        document.getElementById("unidade-conectada").textContent =
            usuario.nomeUnidade || "Central de Regulação";

        configurarEventos();
        await carregarUnidades();
    } catch (erro) {
        console.error("Erro ao verificar sessão:", erro);
        if (isPaginaNovoGestor) {
            window.location.href = "index.html";
        }
    }
});

async function carregarUnidades() {
    const selectUnidade = document.getElementById("idUniPresente");
    try {
        const unidades = (await apiFetch("/UnidadeSaude")) || [];
        selectUnidade.innerHTML = `<option value="">Selecione a unidade...</option>`;

        unidades.forEach((u) => {
            const opt = document.createElement("option");
            opt.value = u.idUnidade ?? u.IdUnidade;
            opt.textContent = u.nomeUnidade ?? u.NomeUnidade;
            selectUnidade.appendChild(opt);
        });
    } catch (erro) {
        selectUnidade.innerHTML = `<option value="">Erro ao carregar unidades</option>`;
        mostrarFeedback("Não foi possível carregar a lista de unidades.", "erro");
    }
}

function configurarEventos() {
    // Logout (mesmo padrão do nova-solicitacao.js)
    document.getElementById("btn-sair").addEventListener("click", async () => {
        try {
            await apiFetch("/Auth/logout", { method: "POST" });
        } finally {
            window.location.href = "index.html";
        }
    });

    // Salvar novo gestor
    document.getElementById("btn-salvar-gestor").addEventListener("click", cadastrarGestor);
}

async function cadastrarGestor() {
    limparFeedback();

    const nomeGestor = document.getElementById("nomeGestor").value.trim();
    const email = document.getElementById("email").value.trim();
    const perfil = document.getElementById("perfil").value;
    const idUniPresente = parseInt(document.getElementById("idUniPresente").value, 10);
    const senha = document.getElementById("senha").value;
    const confirmarSenha = document.getElementById("confirmarSenha").value;

    if (!nomeGestor || !email || !perfil || Number.isNaN(idUniPresente) || !senha) {
        mostrarFeedback("Preencha todos os campos obrigatórios (*) antes de cadastrar.", "erro");
        return;
    }

    if (senha !== confirmarSenha) {
        mostrarFeedback("As senhas informadas não coincidem.", "erro");
        return;
    }

    const btn = document.getElementById("btn-salvar-gestor");
    btn.disabled = true;
    btn.textContent = "Cadastrando...";

    const payload = {
        nomeGestor,
        email,
        senha,
        perfil,
        idUnidade: idUniPresente
    };

    try {
        await apiFetch("/Gestor", {
            method: "POST",
            body: JSON.stringify(payload)
        });

        mostrarFeedback("Gestor cadastrado com sucesso! Redirecionando para o painel...", "sucesso");

        setTimeout(() => {
            window.location.href = "dashboard.html";
        }, 1400);
    } catch (erro) {
        mostrarFeedback(erro.message || "Não foi possível cadastrar o gestor.", "erro");
        btn.disabled = false;
        btn.textContent = "Cadastrar gestor";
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