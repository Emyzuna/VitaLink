USE VitaLink;
GO

-- 1. UNIDADES DE SAÚDE (Gerará Id_Unidade de 1 a 5)
INSERT INTO Unidade_Saude (Nome_Unidade, Tipo, Cidade) VALUES
('UPA Zona Norte - Dr. Fernando Franco', 'UPA', 'Aracaju'),
('UPA Zona Sul - Nestor Piva', 'UPA', 'Aracaju'),
('Hospital de Urgência Regional (HUSE)', 'HOSPITAL', 'Aracaju'),
('Hospital Universitário São Lucas', 'HOSPITAL', 'Aracaju'),
('Hospital Metropolitano do Coração', 'HOSPITAL', 'Nossa Senhora do Socorro');
GO

-- 2. GESTORES (Gerará Id_Gestor de 1 a 5 | Senha hash BCrypt: VitaLink@2026)
INSERT INTO Gestor (Id_UniPresente, Nome_Gestor, Email, Senha_Hash, Perfil) VALUES
(1, 'Administrador VitaLink', 'admin@vitalink.com', 'a665a45920422f9d417e4867efdc4fb8a04a1f3fff1fa07e998e86f7f7a27ae3', 'Admin'),
(1, 'Dra. Emi Tutubas', 'tutuba.upa@vitalink.com', '$2a$11$rBnK7zQ8X9yW2vL4mN6pOeJ5hG3fD1sA8kL0qW9eR7tY5uI3oP1aK', 'MedicoUPA'),
(2, 'Dr. Carlos Eduardo Silva', 'carlos.upa@vitalink.com', '$2a$11$rBnK7zQ8X9yW2vL4mN6pOeJ5hG3fD1sA8kL0qW9eR7tY5uI3oP1aK', 'MedicoUPA'),
(3, 'Enf. Gestor Roberto Lima', 'roberto.huse@vitalink.com', '$2a$11$rBnK7zQ8X9yW2vL4mN6pOeJ5hG3fD1sA8kL0qW9eR7tY5uI3oP1aK', 'GestorHospital'),
(4, 'Gestora Fernanda Costa', 'fernanda.saolucas@vitalink.com', '$2a$11$rBnK7zQ8X9yW2vL4mN6pOeJ5hG3fD1sA8kL0qW9eR7tY5uI3oP1aK', 'GestorHospital'),
(5, 'Gestor Wallce Junior', 'wall.coracao@vitalink.com', '$2a$11$rBnK7zQ8X9yW2vL4mN6pOeJ5hG3fD1sA8kL0qW9eR7tY5uI3oP1aK', 'GestorHospital');
GO

-- 3. LEITOS (Gerará Id_Leito de 1 a 5)
INSERT INTO Leito (Id_Hospital, Especialidade, Total, Disponiveis) VALUES
(3, 'UTI Adulto', 20, 4),
(3, 'Neurologia', 10, 1), -- Apenas 1 vaga livre (cenário de concorrência)
(4, 'Ortopedia', 15, 0),  -- Lotado (cenário sem vagas)
(4, 'UTI Adulto', 12, 2),
(5, 'Cardiologia', 18, 5);
GO

-- 4. TRANSFERÊNCIAS (Gerará Id_Transferencia de 1 a 5)
INSERT INTO Transferencia (
    Id_Upa, Id_Leito, Iniciais, Idade, Especialidade, 
    Saturacao, Freq_Cardiaca, Pressao, Score, Risco, Status, Criado_Em
) VALUES
(1, 5, 'J.M.S.', 68, 'Cardiologia', 86, 134, 88, 92, 'VERMELHO', 'Admitido', DATEADD(HOUR, -3, GETDATE())),
(2, 1, 'A.C.R.', 54, 'UTI Adulto', 89, 122, 95, 84, 'VERMELHO', 'EmTransito', DATEADD(MINUTE, -45, GETDATE())),
(1, 2, 'M.L.O.', 41, 'Neurologia', 92, 115, 110, 65, 'LARANJA', 'LeitoReservado', DATEADD(MINUTE, -20, GETDATE())),
(2, NULL, 'R.P.N.', 33, 'Ortopedia', 96, 98, 120, 35, 'AMARELO', 'Solicitado', DATEADD(MINUTE, -10, GETDATE())),
(1, 4, 'E.F.B.', 75, 'UTI Adulto', 88, 128, 90, 88, 'VERMELHO', 'Admitido', DATEADD(HOUR, -5, GETDATE()));
GO

-- 5. HISTÓRICO DE STATUS
INSERT INTO Historico (Id_Transferencia, Id_Gestor, Status_Antigo, Status_Novo, Data_Hora) VALUES
(1, 1, NULL, 'Solicitado', DATEADD(HOUR, -3, GETDATE())),
(1, 1, 'Solicitado', 'LeitoReservado', DATEADD(MINUTE, -175, GETDATE())),
(1, 1, 'LeitoReservado', 'EmTransito', DATEADD(MINUTE, -160, GETDATE())),
(1, 5, 'EmTransito', 'Admitido', DATEADD(MINUTE, -130, GETDATE())),
(2, 2, NULL, 'Solicitado', DATEADD(MINUTE, -45, GETDATE())),
(2, 2, 'Solicitado', 'LeitoReservado', DATEADD(MINUTE, -42, GETDATE())),
(2, 2, 'LeitoReservado', 'EmTransito', DATEADD(MINUTE, -30, GETDATE())),
(3, 1, NULL, 'Solicitado', DATEADD(MINUTE, -20, GETDATE())),
(3, 1, 'Solicitado', 'LeitoReservado', DATEADD(MINUTE, -18, GETDATE())),
(4, 2, NULL, 'Solicitado', DATEADD(MINUTE, -10, GETDATE()));
GO
