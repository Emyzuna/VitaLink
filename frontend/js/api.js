import { API_BASE_URL } from "./config.js";

export async function apiFetch(endpoint, options = {}) {
    const response = await fetch(`${API_BASE_URL}${endpoint}`, {
        ...options,
        credentials: "include",
        headers: {
            "Content-Type": "application/json",
            ...(options.headers || {})
        }
    });

    if (response.status === 401) {
        if (!window.location.pathname.endsWith("index.html")) {
            window.location.href = "index.html";
        }
        throw new Error("E-mail ou senha inválidos.");
    }

    if (!response.ok) {
        const erroTexto = await response.text();
        throw new Error(erroTexto || `Erro ${response.status}`);
    }

    const contentType = response.headers.get("content-type");
    if (contentType && contentType.includes("application/json")) {
        return await response.json();
    }
    return null;
}