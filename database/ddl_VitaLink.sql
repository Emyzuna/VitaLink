CREATE DATABASE VitaLink;
GO

USE VitaLink;
GO

-- Tabela de Unidades de Saúde (UPAs e Hospitais)
CREATE TABLE Unidade_Saude (
    Id_Unidade INT IDENTITY(1,1) PRIMARY KEY,
    Nome_Unidade NVARCHAR(120) NOT NULL,
    Tipo NVARCHAR(20) NOT NULL,
    Cidade NVARCHAR(80) NOT NULL,
    CONSTRAINT chk_Unidade_Tipo CHECK (Tipo IN ('UPA', 'HOSPITAL'))
);
GO

-- Tabela de Gestores (Médicos Reguladores e Gestores de Leitos)
CREATE TABLE Gestor (
    Id_Gestor INT IDENTITY(1,1) PRIMARY KEY,
    Id_UniPresente INT NOT NULL,
    Nome_Gestor NVARCHAR(100) NOT NULL,
    Email NVARCHAR(150) NOT NULL UNIQUE,
    Senha_Hash NVARCHAR(255) NOT NULL,
    Perfil NVARCHAR(20) NOT NULL,
    CONSTRAINT fk_Gestor_Unidade FOREIGN KEY (Id_UniPresente) REFERENCES Unidade_Saude(Id_Unidade),
    CONSTRAINT chk_Gestor_Perfil CHECK (Perfil IN ('MedicoUPA', 'GestorHospital', 'Admin'))
);
GO

-- Tabela de Capacidade de Leitos por Especialidade nos Hospitais
CREATE TABLE Leito (
    Id_Leito INT IDENTITY(1,1) PRIMARY KEY,
    Id_Hospital INT NOT NULL,
    Especialidade NVARCHAR(60) NOT NULL,
    Total INT NOT NULL,
    Disponiveis INT NOT NULL,
    CONSTRAINT fk_Leito_Hospital FOREIGN KEY (Id_Hospital) REFERENCES Unidade_Saude(Id_Unidade),
    CONSTRAINT chk_Leito_Total CHECK (Total >= 0),
    CONSTRAINT chk_Leito_Disponiveis CHECK (Disponiveis >= 0 AND Disponiveis <= Total),
    CONSTRAINT uq_Hospital_Especialidade UNIQUE (Id_Hospital, Especialidade)
);
GO

-- Tabela de Solicitações de Transferência e Triagem Clínica
CREATE TABLE Transferencia (
    Id_Transferencia INT IDENTITY(1,1) PRIMARY KEY,
    Id_Upa INT NOT NULL,
    Id_Leito INT NULL,
    Iniciais NVARCHAR(15) NOT NULL,
    Idade INT NOT NULL,
    Especialidade NVARCHAR(60) NOT NULL,
    Saturacao INT NOT NULL,
    Freq_Cardiaca INT NOT NULL,
    Pressao INT NOT NULL,
    Score INT NOT NULL,
    Risco NVARCHAR(20) NOT NULL,
    Status NVARCHAR(25) NOT NULL DEFAULT 'Solicitado',
    Criado_Em DATETIME2 NOT NULL DEFAULT GETDATE(),
    CONSTRAINT fk_Transf_Upa FOREIGN KEY (Id_Upa) REFERENCES Unidade_Saude(Id_Unidade),
    CONSTRAINT fk_Transf_Leito FOREIGN KEY (Id_Leito) REFERENCES Leito(Id_Leito),
    CONSTRAINT chk_Transf_Score CHECK (Score BETWEEN 0 AND 100),
    CONSTRAINT chk_Transf_Risco CHECK (Risco IN ('VERMELHO', 'LARANJA', 'AMARELO')),
    CONSTRAINT chk_Transf_Status CHECK (Status IN ('Solicitado', 'LeitoReservado', 'EmTransito', 'Admitido', 'Cancelado'))
);
GO

-- Tabela de Auditoria / Linha do Tempo das Transferências
CREATE TABLE Historico (
    Id_Historico INT IDENTITY(1,1) PRIMARY KEY,
    Id_Transferencia INT NOT NULL,
    Id_Gestor INT NOT NULL,
    Status_Antigo NVARCHAR(25) NULL,
    Status_Novo NVARCHAR(25) NOT NULL,
    Data_Hora DATETIME2 NOT NULL DEFAULT GETDATE(),
    CONSTRAINT fk_Hist_Transf FOREIGN KEY (Id_Transferencia) REFERENCES Transferencia(Id_Transferencia) ON DELETE CASCADE,
    CONSTRAINT fk_Hist_Gestor FOREIGN KEY (Id_Gestor) REFERENCES Gestor(Id_Gestor)
);
GO
