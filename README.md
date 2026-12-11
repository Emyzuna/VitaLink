# 🏥 VitaLink — Sistema Inteligente de Regulação de Leitos e Transferências Inter-hospitalares

> Plataforma web de despacho e regulação hospitalar em tempo real que automatiza a triagem clínica de pacientes graves e garante a reserva transacional de leitos especializados entre UPAs e hospitais.

![Status](https://img.shields.io/badge/Status-Em_Desenvolvimento-yellow)
![.NET](https://img.shields.io/badge/.NET-7.0-512BD4?logo=dotnet)
![SQL Server](https://img.shields.io/badge/SQL_Server-CC2927?logo=microsoftsqlserver&logoColor=white)
![License](https://img.shields.io/badge/SENAI-Projeto_Final_2026-blue)

🔗 **Links Rápidos:**
* 🎥 **Vídeo Demonstrativo (3 a 5 min):** *(https://drive.google.com/file/d/1Bj0cHBoJxlBydy9VKa4uyoXiwehMBJO6/view?usp=sharing)*
* 🌐 **Aplicação em Produção (Deploy):** *[Indisponível no momento]*

---

## 📋 Sobre o Projeto

Na rede de urgência e emergência, a transferência de pacientes críticos de Unidades de Pronto Atendimento (UPAs) para hospitais de referência ainda enfrenta gargalos causados por comunicação manual e falta de visibilidade imediata sobre vagas disponíveis.

O **VitaLink** resolve esse problema conectando **Médicos Reguladores (UPAs)** e **Gestores de Leitos (Hospitais)** em um fluxo digital unificado, com classificação automática de risco clínico (inspirada no Protocolo de Manchester), ranqueamento inteligente de vagas compatíveis e bloqueio atômico de leitos para evitar conflitos de reserva.

### 🎯 Principais Funcionalidades (MVP)
- **RF01 — Autenticação e Controle de Acesso (RBAC):** Login seguro via JWT com perfis distintos (`MedicoUPA`, `GestorHospital` e `Admin`), incluindo painel administrativo exclusivo para cadastro, edição e exclusão de gestores.
- **RF02 — Gestão de Capacidade Hospitalar:** Atualização em tempo real de leitos totais e disponíveis por especialidade (UTI Adulto, Cardiologia, Neurologia, Ortopedia).
- **RF03 — Triagem Automática e Reserva Atômica:** Cálculo automático do *Score de Gravidade* (0 a 100) a partir dos sinais vitais (Saturação O₂, Frequência Cardíaca e Pressão Sistólica), ranqueamento de hospitais compatíveis e reserva transacional da vaga.
- **RF04 — Rastreabilidade e Monitoramento:** Máquina de estados auditável (`Solicitado` → `LeitoReservado` → `EmTransito` → `Admitido` ou `Cancelado`) com linha do tempo detalhada e indicadores de ocupação.

---

## 🛠️ Stack Tecnológica

- **Back-end:** C# / ASP.NET Core Web API (.NET 7.0)
- **ORM:** Entity Framework Core 7.0 (`Microsoft.EntityFrameworkCore.SqlServer`)
- **Banco de Dados:** Microsoft SQL Server (SSMS)
- **Front-end:** HTML5, CSS3 e JavaScript Vanilla (ES6+)
- **Segurança:** Autenticação Bearer JWT + Hash de senhas com BCrypt
- **Metodologia de Engenharia:** Spec-Driven Design (SDD), Behavior-Driven Development (BDD) & GitFlow

---

## 📂 Estrutura do Repositório

```text
VitaLink/
├── backend/         # API RESTful em ASP.NET Core (.NET 7.0)
├── frontend/        # Interface Web responsiva (UPA & Hospital)
├── database/        # DER (der.png), DDL (ddl_vitalink.sql) e Seed (seed_vitalink.sql)
├── docs/            # Template SDD, Matriz de RFs, Cenários BDD e Prints
│   └── prints/      # Capturas de tela do sistema em execução
└── README.md        # Documentação principal do projeto
```

---

## 🚀 Como Rodar o Projeto Localmente

### 1. Pré-requisitos
- [.NET 7.0 SDK](https://dotnet.microsoft.com/pt-br/download/dotnet/7.0)
- [Microsoft SQL Server](https://www.microsoft.com/pt-br/sql-server/sql-server-downloads) e SQL Server Management Studio (SSMS)
- [Git](https://git-scm.com/) e VS Code (com extensão *Live Server* recomendada para o front-end)

### 2. Clonar o Repositório
```bash
git clone [https://github.com/Emyzuna/VitaLink.git](https://github.com/Emyzuna/VitaLink.git)
cd VitaLink
```

### 3. Configurar o Banco de Dados (SQL Server)
1. Abra o **SQL Server Management Studio (SSMS)** e conecte-se à sua instância local.
2. Abra e execute o script `database/ddl_vitalink.sql` para criar o banco `vitalink_db` e todas as tabelas.
3. Em seguida, abra e execute o script `database/seed_vitalink.sql` para popular as unidades de saúde, leitos e usuários de teste.

### 4. Configurar e Iniciar o Back-end (.NET 7.0)
1. Navegue até a pasta do back-end:
   ```bash
   cd backend
   ```
2. No arquivo `appsettings.json`, ajuste a `DefaultConnection` com o nome do seu servidor SQL Server local:
   ```json
   "ConnectionStrings": {
     "DefaultConnection": "Server=localhost;Database=vitalink_db;Trusted_Connection=True;TrustServerCertificate=True;"
   }
   ```
3. Restaure os pacotes e inicie a API:
   ```bash
   dotnet restore
   dotnet run
   ```
   A API e a documentação Swagger estarão disponíveis em `http://localhost:5000/swagger` (ou na porta exibida no terminal).

### 5. Iniciar o Front-end
1. Abra a pasta `frontend/` no VS Code.
2. Clique com o botão direito em `index.html` e selecione **Open with Live Server** (ou abra o arquivo diretamente no navegador).

---

## 👁️ Wireframes (Modelagem Visual)

**1. Tela — Login de Usuário:**
<img width="1044" height="700" alt="Wireframe Login de Usuário" src="https://github.com/Emyzuna/VitaLink/blob/main/docs/prints/Tela%20de%20login.png" />

**2. Tela — Visão Geral do Hospital:**
<img width="1041" height="750" alt="Wireframe Painel da UPA" src="https://github.com/Emyzuna/VitaLink/blob/main/docs/prints/Vis%C3%A3o%20Geral%20Hospitalar.png" />

**3. Tela — Nova Solicitação de Transferência:**
<img width="1041" height="750" alt="Wireframe Nova Solicitação e Triagem" src="https://github.com/Emyzuna/VitaLink/blob/main/docs/prints/Novo%20pedido%20de%20Transfer%C3%AAncia.png" />

**4. Tela — Hospitais e Vagas Compatíveis:**
<img width="1041" height="750" alt="Hospitais Disponíveis" src="https://github.com/Emyzuna/VitaLink/blob/main/docs/prints/Hospitais%20Compat%C3%ADveis.png" />

**5. Tela — Acompanhamento de Transferência:**
<img width="1041" height="750" alt="Acompanhamento de Transferência" src="https://github.com/Emyzuna/VitaLink/blob/main/docs/prints/Acompanhamento%20de%20tranfer%C3%AAncia%2004.png" />

**6. Tela — Histórico de Transferência:**
<img width="1041" height="750" alt="Histórico de Transferência" src="https://github.com/Emyzuna/VitaLink/blob/main/docs/prints/Hist%C3%B3rico%20de%20Transfer%C3%AAncia.png" />

**7. Tela — Adicionar Gestor:**
<img width="1041" height="750" alt="tela-gestor" src="https://github.com/Emyzuna/VitaLink/blob/develop/docs/prints/tela-gestor.jpg?raw=true" />

**8. Tela — Lista de Gestores:**
<img width="1041" height="750" alt="tela-ListaGestor" src="https://github.com/Emyzuna/VitaLink/blob/develop/docs/prints/tela-ListaGestor.jpg?raw=true" />
<img width="1041" height="750" alt="tela-ListaGestor-Atencao" src="https://github.com/Emyzuna/VitaLink/blob/develop/docs/prints/tela-ListaGestor-Atencao.jpg?raw=true" />


---

## 📸 Capturas de Tela (Sistema em Execução)

> *Os prints da aplicação finalizada serão adicionados nesta seção a partir de `./docs/prints/`.*

| Tela de Login (RBAC) | Triagem & Solicitação (UPA) |
| :---: | :---: |
| ![Login](./docs/prints/login.png) | ![Triagem UPA](./docs/prints/Visão%20Hospitalar.png) |

| Gestão de Leitos (Hospital) | Linha do Tempo da Transferência |
| :---: | :---: |
| ![Gestão de Leitos](./docs/prints/Gestão%20de%20Leitos.png) | ![Timeline](./docs/prints/Linha%20do%20Tempo.png) |

---

## 📄 Documentação de Engenharia (SDD & BDD)

* 📐 **Diagrama Entidade-Relacionamento (DER):** [`/database/der.png`](./database/der.png)
* 🗄️ **Scripts SQL Server (DDL & Seed):** [`/database/`](./database)
* 📑 **Especificação Técnica (SDD), RFs e Cenários BDD:** [`/docs/`](./docs)

---

## 👥 Equipe de Desenvolvimento — SENAI 2026

* **[Carlos Eduardo]**
* **[Wallace Alves]**
* **[Nicolas Ricardo]**
