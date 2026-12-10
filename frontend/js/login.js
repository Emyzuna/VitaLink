import { apiFetch } from "./api.js";

const form = document.getElementById("form-login");
const mensagemErro = document.getElementById("mensagem-erro");
const btnEntrar = document.getElementById("btn-entrar");
const inputSenha = document.getElementById("senha");
const btnToggleSenha = document.getElementById("btn-toggle-senha");
const linkAjudaAcesso = document.getElementById("link-ajuda-acesso");

// Alternar visibilidade da senha
btnToggleSenha.addEventListener("click", () => {
    const mostrando = inputSenha.type === "text";
    inputSenha.type = mostrando ? "password" : "text";
});

// Aviso informativo caso cliquem em "Fale com o administrador"
linkAjudaAcesso.addEventListener("click", (event) => {
    event.preventDefault();
    exibirErro("Para solicitar credenciais ou redefinir a senha, contate o gestor da sua UPA ou Hospital.");
});

form.addEventListener("submit", async (event) => {
    event.preventDefault();
    ocultarErro();

    const email = document.getElementById("email").value.trim();
    const senha = inputSenha.value;

    btnEntrar.disabled = true;
    btnEntrar.textContent = "Autenticando...";

    try {
        await apiFetch("/Auth/login", {
            method: "POST",
            body: JSON.stringify({ email, senha })
        });

        window.location.href = "dashboard.html";
    } catch (erro) {
        const msg = erro.message && !erro.message.includes("Failed to fetch") && !erro.message.includes("NetworkError")
            ? erro.message
            : "Não foi possível conectar à API. Verifique se o back-end está em execução.";

        exibirErro(msg);
        btnEntrar.disabled = false;
        btnEntrar.textContent = "Entrar na plataforma";
    }
});

function exibirErro(texto) {
    mensagemErro.textContent = texto;
    mensagemErro.hidden = false;
}

function ocultarErro() {
    mensagemErro.textContent = "";
    mensagemErro.hidden = true;
}