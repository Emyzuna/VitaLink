import { apiFetch } from "./api.js";

let gestoresCache = [];
let usuarioLogadoId = null;

document.addEventListener("DOMContentLoaded", async () => {
    const isPaginaGerenciar = Boolean(document.getElementById("lista-gestores"));

    try {
        const usuario = await apiFetch("/Auth/me");
        if (!usuario) return;

        usuarioLogadoId = usuario.idGestor ?? usuario.id;

        const isAdmin = usuario.perfil === "Admin";
        const navNovoGestor = document.getElementById("nav-novo-gestor");
        const navGerenciar = document.getElementById("nav-gerenciar-gestores");
        if (navNovoGestor) navNovoGestor.hidden = !isAdmin;
        if (navGerenciar) navGerenciar.hidden = !isAdmin;

        if (!isPaginaGerenciar) return;

        // Bloqueia acesso direto pela URL se não for Admin
        if (!isAdmin) {
            window.location.href = "dashboard.html";
            return;
        }

        document.getElementById("usuario-nome").textContent = usuario.nome || "Administrador";
        document.getElementById("usuario-perfil").textContent = "Administrador";
        document.getElementById("unidade-conectada").textContent = usuario.nomeUnidade || "Central de Regulação";

        configurarEventos();
        await carregarUnidadesModal();
        await carregarGestores();
    } catch (erro) {
        console.error("Erro ao verificar sessão:", erro);
        if (isPaginaGerenciar) {
            window.location.href = "index.html";
        }
    }
});

function configurarEventos() {
    document.getElementById("btn-sair")?.addEventListener("click", async () => {
        try {
            await apiFetch("/Auth/logout", { method: "POST" });
        } finally {
            window.location.href = "index.html";
        }
    });

    document.getElementById("btn-cancelar-edicao").addEventListener("click", () => {
        document.getElementById("modal-editar").hidden = true;
    });

    document.getElementById("btn-salvar-edicao").addEventListener("click", salvarEdicao);
}

async function carregarUnidadesModal() {
    const select = document.getElementById("edit-idUnidade");
    try {
        const unidades = (await apiFetch("/UnidadeSaude")) || [];
        select.innerHTML = `<option value="">Selecione a unidade...</option>`;
        unidades.forEach((u) => {
            const opt = document.createElement("option");
            opt.value = u.idUnidade ?? u.IdUnidade;
            opt.textContent = u.nomeUnidade ?? u.NomeUnidade;
            select.appendChild(opt);
        });
    } catch {
        select.innerHTML = `<option value="">Erro ao carregar unidades</option>`;
    }
}

async function carregarGestores() {
    const tbody = document.getElementById("lista-gestores");
    try {
        gestoresCache = (await apiFetch("/Gestor")) || [];

        if (gestoresCache.length === 0) {
            tbody.innerHTML = `<tr><td colspan="5">Nenhum gestor cadastrado.</td></tr>`;
            return;
        }

        tbody.innerHTML = gestoresCache.map((g) => {
            const id = g.idGestor ?? g.IdGestor;
            const nome = g.nomeGestor ?? g.NomeGestor;
            const email = g.email ?? g.Email;
            const perfil = g.perfil ?? g.Perfil;
            const unidade = g.nomeUnidade ?? g.NomeUnidade ?? "-";

            return `
                <tr>
                    <td>${nome}</td>
                    <td>${email}</td>
                    <td>${perfil}</td>
                    <td>${unidade}</td>
                    <td class="text-right">
                        <button type="button" class="btn-secondary" data-editar="${id}">Editar</button>
                        <button type="button" class="btn-logout" data-excluir="${id}">Excluir</button>
                    </td>
                </tr>
            `;
        }).join("");

        tbody.querySelectorAll("[data-editar]").forEach((btn) => {
            btn.addEventListener("click", () => abrirModalEdicao(Number(btn.dataset.editar)));
        });

        tbody.querySelectorAll("[data-excluir]").forEach((btn) => {
            btn.addEventListener("click", () => excluirGestor(Number(btn.dataset.excluir)));
        });
    } catch (erro) {
        tbody.innerHTML = `<tr><td colspan="5">Erro ao carregar gestores.</td></tr>`;
        mostrarFeedback(erro.message || "Não foi possível carregar os gestores.", "erro");
    }
}

function abrirModalEdicao(id) {
    const gestor = gestoresCache.find((g) => (g.idGestor ?? g.IdGestor) === id);
    if (!gestor) return;

    document.getElementById("edit-idGestor").value = id;
    document.getElementById("edit-nomeGestor").value = gestor.nomeGestor ?? gestor.NomeGestor ?? "";
    document.getElementById("edit-email").value = gestor.email ?? gestor.Email ?? "";
    document.getElementById("edit-perfil").value = gestor.perfil ?? gestor.Perfil ?? "MedicoUPA";
    document.getElementById("edit-idUnidade").value = gestor.idUnidade ?? gestor.IdUniPresente ?? "";
    document.getElementById("edit-senha").value = "";

    document.getElementById("modal-editar").hidden = false;
}

async function salvarEdicao() {
    const id = document.getElementById("edit-idGestor").value;
    const payload = {
        nomeGestor: document.getElementById("edit-nomeGestor").value.trim(),
        email: document.getElementById("edit-email").value.trim(),
        perfil: document.getElementById("edit-perfil").value,
        idUnidade: parseInt(document.getElementById("edit-idUnidade").value, 10),
        senha: document.getElementById("edit-senha").value
    };

    if (!payload.nomeGestor || !payload.email || Number.isNaN(payload.idUnidade)) {
        mostrarFeedback("Preencha nome, e-mail e unidade.", "erro");
        return;
    }

    const btn = document.getElementById("btn-salvar-edicao");
    btn.disabled = true;

    try {
        await apiFetch(`/Gestor/${id}`, {
            method: "PUT",
            body: JSON.stringify(payload)
        });

        document.getElementById("modal-editar").hidden = true;
        mostrarFeedback("Gestor atualizado com sucesso!", "sucesso");
        await carregarGestores();
    } catch (erro) {
        mostrarFeedback(erro.message || "Erro ao atualizar gestor.", "erro");
    } finally {
        btn.disabled = false;
    }
}

function confirmarAcao(mensagem) {
  return new Promise((resolve) => {
    const modal = document.getElementById("modal-confirmacao");
    const msgEl = document.getElementById("mensagem-confirmacao");
    const btnConfirmar = document.getElementById("btn-confirmar-acao");
    const btnCancelar = document.getElementById("btn-cancelar-confirmacao");

    msgEl.textContent = mensagem;
    modal.hidden = false;

    function fechar(resultado) {
      modal.hidden = true;
      btnConfirmar.removeEventListener("click", onConfirmar);
      btnCancelar.removeEventListener("click", onCancelar);
      modal.removeEventListener("click", onBackdrop);
      document.removeEventListener("keydown", onEsc);
      resolve(resultado);
    }

    function onConfirmar() {
      fechar(true);
    }

    function onCancelar() {
      fechar(false);
    }

    function onBackdrop(event) {
      if (event.target === modal) fechar(false);
    }

    function onEsc(event) {
      if (event.key === "Escape") fechar(false);
    }

    btnConfirmar.addEventListener("click", onConfirmar);
    btnCancelar.addEventListener("click", onCancelar);
    modal.addEventListener("click", onBackdrop);
    document.addEventListener("keydown", onEsc);
  });
}

async function excluirGestor(id) {
  if (id === usuarioLogadoId) {
    mostrarFeedback("ATENÇÃO: você não pode excluir o próprio usuário logado.", "erro");
    return;
  }

  const confirmado = await confirmarAcao("Tem certeza que deseja excluir este gestor?");
  if (!confirmado) return;

  try {
    await apiFetch(`/Gestor/${id}`, { method: "DELETE" });
    mostrarFeedback("Gestor excluído com sucesso!", "sucesso");
    await carregarGestores();
  } catch (erro) {
    const motivo = erro.message || "não foi possível excluir o gestor (pode haver transferências vinculadas).";
    mostrarFeedback(`ATENÇÃO: ${motivo}`, "erro");
  }
}

function mostrarFeedback(texto, tipo) {
    const box = document.getElementById("feedback-box");
    box.textContent = texto;
    box.className = `feedback-banner ${tipo}`;
    box.hidden = false;
}