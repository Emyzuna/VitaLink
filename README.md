# 🏥 VitaLink — Sistema Inteligente de Regulação de Leitos e Transferências Inter-hospitalares

> Plataforma web de despacho e regulação hospitalar em tempo real que automatiza a triagem clínica de pacientes graves e garante a reserva transacional de leitos especializados entre UPAs e hospitais.

![Status](https://img.shields.io/badge/Status-Em_Desenvolvimento-yellow)
![.NET](https://img.shields.io/badge/.NET-8.0-512BD4?logo=dotnet)
![MySQL](https://img.shields.io/badge/MySQL-8.0-4479A1?logo=mysql&logoColor=white)
![License](https://img.shields.io/badge/SENAI-Projeto_Final_2026-blue)

---

## 📋 Sobre o Projeto

Na rede de urgência e emergência, a transferência de pacientes críticos de Unidades de Pronto Atendimento (UPAs) para hospitais de referência ainda enfrenta gargalos causados por comunicação manual e falta de visibilidade imediata sobre vagas disponíveis.

O **VitaLink** resolve esse problema conectando **Médicos Reguladores (UPAs)** e **Gestores de Leitos (Hospitais)** em um fluxo digital unificado, com classificação automática de risco clínico (inspirada no Protocolo de Manchester), ranqueamento inteligente de vagas compatíveis e bloqueio atômico de leitos para evitar conflitos de reserva.

### 🎯 Principais Funcionalidades (MVP)
- **RF01 — Autenticação e Controle de Acesso (RBAC):** Login seguro via JWT com perfis distintos (`MedicoUPA` e `GestorHospital`).
- **RF02 — Gestão de Capacidade Hospitalar:** Atualização em tempo real de leitos totais e disponíveis por especialidade (UTI Adulto, Cardiologia, Neurologia, Ortopedia).
- **RF03 — Triagem Automática e Reserva Atômica:** Cálculo automático do *Score de Gravidade* (0 a 100) a partir dos sinais vitais (Saturação O₂, Frequência Cardíaca e Pressão Sistólica), ranqueamento de hospitais compatíveis e reserva transacional da vaga.
- **RF04 — Rastreabilidade e Monitoramento:** Máquina de estados auditável (`Solicitado` → `LeitoReservado` → `EmTransito` → `Admitido`) com linha do tempo detalhada e indicadores de ocupação.

---

## 🛠️ Stack Tecnológica

- **Back-end:** C# / ASP.NET Core Web API (.NET 8)
- **ORM:** Entity Framework Core 8 (Pomelo MySQL)
- **Banco de Dados:** MySQL 8.0
- **Front-end:** HTML5, CSS3 e JavaScript Vanilla (ES6+)
- **Segurança:** Autenticação Bearer JWT + Hash de senhas com BCrypt
- **Metodologia de Engenharia:** Spec-Driven Design (SDD) & Behavior-Driven Development (BDD)

---

## 📂 Estrutura do Repositório

```text
VitaLink/
├── backend/         # API RESTful em ASP.NET Core (.NET 8)
├── frontend/        # Interface Web responsiva (UPA & Hospital)
├── database/        # DER (der.png), DDL (ddl_vitalink.sql) e Seed (seed_vitalink.sql)
├── docs/            # Spec-Driven Design (SDD), Matriz de RFs, BDD e Wireframes
└── README.md        # Documentação principal do projeto

##👁️ WireFrame

1 tela- Login de usuário: <img width="1044" height="723" alt="image" src="https://github.com/user-attachments/assets/94b91cf5-b639-40a7-80e7-377771199cb1" />
2 tela- Painel da UPA: <img width="1041" height="722" alt="image" src="https://github.com/user-attachments/assets/59b033f4-ba70-4425-bcfa-f6b30b83b3d8" />
3 tela- Nova solicitação e triagem: <img width="1041" height="719" alt="image" src="https://github.com/user-attachments/assets/36527abc-9102-4b45-a8a8-28a1d8e6410c" />
4 tela- Hospitais e Vagas compatíveis: 
5 tela- Painel do Hospital:
6 tela- Gestão de Leitos:
7 tela- Transferências Recebidas:
8 tela- Acompanhamento de transferência:
9 tela- Histórico de transferência:

