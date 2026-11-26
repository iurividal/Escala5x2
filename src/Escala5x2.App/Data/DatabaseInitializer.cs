using System.Data;
using Dapper;
using Microsoft.Data.Sqlite;

namespace Escala5x2.App.Data;

public static class DatabaseInitializer
{
    public static void Initialize(string connectionString = "Data Source=escala.db;Foreign Keys=True;")
    {
        var builder = new SqliteConnectionStringBuilder(connectionString)
        {
            ForeignKeys = true
        };
        using var connection = new SqliteConnection(builder.ConnectionString);
        connection.Open();

        using (var pragmaCmd = connection.CreateCommand())
        {
            pragmaCmd.CommandText = "PRAGMA foreign_keys = ON;";
            pragmaCmd.ExecuteNonQuery();
        }

        const string ddl = """
            CREATE TABLE IF NOT EXISTS Empresa (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Nome TEXT NOT NULL,
                Segmento TEXT,
                Telefone TEXT,
                LogoUrl TEXT
            );

            CREATE TABLE IF NOT EXISTS HorarioFuncionamento (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                TipoDia TEXT NOT NULL,
                HoraAbertura TEXT NOT NULL,
                HoraFechamento TEXT NOT NULL,
                Abre INTEGER NOT NULL DEFAULT 1
            );

            CREATE TABLE IF NOT EXISTS Setor (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Nome TEXT NOT NULL,
                MaxFolgasSimultaneas INTEGER NOT NULL DEFAULT 1
            );

            CREATE TABLE IF NOT EXISTS Turno (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Nome TEXT NOT NULL,
                TipoDia TEXT NOT NULL,
                Entrada TEXT NOT NULL,
                Saida TEXT NOT NULL,
                IntervaloMinutos INTEGER NOT NULL DEFAULT 60,
                CargaHoraria REAL NOT NULL,
                PossuiHorarioSabado INTEGER NOT NULL DEFAULT 0,
                EntradaSabado TEXT,
                SaidaSabado TEXT,
                IntervaloSabadoMinutos INTEGER DEFAULT 0,
                CargaHorariaSabado REAL DEFAULT 0.0
            );

            CREATE TABLE IF NOT EXISTS Colaborador (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                SetorId INTEGER NOT NULL,
                TurnoPadraoId INTEGER,
                Nome TEXT NOT NULL,
                Matricula TEXT,
                Telefone TEXT,
                Ativo INTEGER NOT NULL DEFAULT 1,
                FOREIGN KEY (SetorId) REFERENCES Setor(Id),
                FOREIGN KEY (TurnoPadraoId) REFERENCES Turno(Id)
            );

            CREATE TABLE IF NOT EXISTS Feriado (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Data TEXT NOT NULL,
                Descricao TEXT NOT NULL,
                AbreEstabelecimento INTEGER NOT NULL DEFAULT 0
            );

            CREATE TABLE IF NOT EXISTS Freelancer (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Nome TEXT NOT NULL,
                Telefone TEXT,
                SetorAptidaoId INTEGER,
                ValorDiaria REAL NOT NULL DEFAULT 0.0,
                FOREIGN KEY (SetorAptidaoId) REFERENCES Setor(Id)
            );

            CREATE TABLE IF NOT EXISTS EscalaMes (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Ano INTEGER NOT NULL,
                Mes INTEGER NOT NULL,
                DataCriacao TEXT NOT NULL,
                Status TEXT NOT NULL DEFAULT 'Rascunho'
            );

            CREATE TABLE IF NOT EXISTS EscalaDia (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                EscalaMesId INTEGER NOT NULL,
                ColaboradorId INTEGER NOT NULL,
                Data TEXT NOT NULL,
                Tipo TEXT NOT NULL,
                TurnoId INTEGER,
                FreelancerId INTEGER,
                IsManualOverride INTEGER NOT NULL DEFAULT 0,
                FOREIGN KEY (EscalaMesId) REFERENCES EscalaMes(Id) ON DELETE CASCADE,
                FOREIGN KEY (ColaboradorId) REFERENCES Colaborador(Id),
                FOREIGN KEY (TurnoId) REFERENCES Turno(Id),
                FOREIGN KEY (FreelancerId) REFERENCES Freelancer(Id)
            );

            CREATE TABLE IF NOT EXISTS EscalaFreelancer (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                EscalaMesId INTEGER NOT NULL,
                SetorId INTEGER NOT NULL,
                FreelancerId INTEGER NOT NULL,
                Data TEXT NOT NULL,
                TurnoId INTEGER,
                Observacoes TEXT,
                FOREIGN KEY (EscalaMesId) REFERENCES EscalaMes(Id) ON DELETE CASCADE,
                FOREIGN KEY (SetorId) REFERENCES Setor(Id),
                FOREIGN KEY (FreelancerId) REFERENCES Freelancer(Id),
                FOREIGN KEY (TurnoId) REFERENCES Turno(Id)
            );

            CREATE INDEX IF NOT EXISTS IX_Colaborador_SetorId ON Colaborador(SetorId);
            CREATE INDEX IF NOT EXISTS IX_EscalaMes_Ano_Mes ON EscalaMes(Ano, Mes);
            CREATE INDEX IF NOT EXISTS IX_EscalaDia_EscalaMesId ON EscalaDia(EscalaMesId);
            CREATE INDEX IF NOT EXISTS IX_EscalaDia_Colaborador_Data ON EscalaDia(ColaboradorId, Data);
            CREATE INDEX IF NOT EXISTS IX_EscalaFreelancer_Mes_Setor ON EscalaFreelancer(EscalaMesId, SetorId);
            CREATE INDEX IF NOT EXISTS IX_EscalaFreelancer_Data ON EscalaFreelancer(Data);
            CREATE INDEX IF NOT EXISTS IX_Feriado_Data ON Feriado(Data);
            """;

        connection.Execute(ddl);

        // Migração incremental de colunas de afastamento em EscalaDia
        var colunasEscalaDia = connection.Query<string>("SELECT name FROM pragma_table_info('EscalaDia');").ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (!colunasEscalaDia.Contains("MotivoAfastamento"))
            connection.Execute("ALTER TABLE EscalaDia ADD COLUMN MotivoAfastamento TEXT;");
        if (!colunasEscalaDia.Contains("DetalheAfastamento"))
            connection.Execute("ALTER TABLE EscalaDia ADD COLUMN DetalheAfastamento TEXT;");
        if (!colunasEscalaDia.Contains("DocumentoNome"))
            connection.Execute("ALTER TABLE EscalaDia ADD COLUMN DocumentoNome TEXT;");
        if (!colunasEscalaDia.Contains("DocumentoBase64"))
            connection.Execute("ALTER TABLE EscalaDia ADD COLUMN DocumentoBase64 TEXT;");

        // Migrações incrementais para Setor e Colaborador
        var colunasSetor = connection.Query<string>("SELECT name FROM pragma_table_info('Setor');").ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (!colunasSetor.Contains("DiasEvitarFolga"))
            connection.Execute("ALTER TABLE Setor ADD COLUMN DiasEvitarFolga TEXT;");

        var colunasColab = connection.Query<string>("SELECT name FROM pragma_table_info('Colaborador');").ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (!colunasColab.Contains("DiaFolgaFixo1"))
            connection.Execute("ALTER TABLE Colaborador ADD COLUMN DiaFolgaFixo1 INTEGER;");
        if (!colunasColab.Contains("DiaFolgaFixo2"))
            connection.Execute("ALTER TABLE Colaborador ADD COLUMN DiaFolgaFixo2 INTEGER;");

        // Migrações incrementais para Turno (horário diferenciado no Sábado)
        var colunasTurno = connection.Query<string>("SELECT name FROM pragma_table_info('Turno');").ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (!colunasTurno.Contains("PossuiHorarioSabado"))
            connection.Execute("ALTER TABLE Turno ADD COLUMN PossuiHorarioSabado INTEGER NOT NULL DEFAULT 0;");
        if (!colunasTurno.Contains("EntradaSabado"))
            connection.Execute("ALTER TABLE Turno ADD COLUMN EntradaSabado TEXT;");
        if (!colunasTurno.Contains("SaidaSabado"))
            connection.Execute("ALTER TABLE Turno ADD COLUMN SaidaSabado TEXT;");
        if (!colunasTurno.Contains("IntervaloSabadoMinutos"))
            connection.Execute("ALTER TABLE Turno ADD COLUMN IntervaloSabadoMinutos INTEGER DEFAULT 0;");
        if (!colunasTurno.Contains("CargaHorariaSabado"))
            connection.Execute("ALTER TABLE Turno ADD COLUMN CargaHorariaSabado REAL DEFAULT 0.0;");

        var colunasHorario = connection.Query<string>("SELECT name FROM pragma_table_info('HorarioFuncionamento');").ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (!colunasHorario.Contains("Abre"))
            connection.Execute("ALTER TABLE HorarioFuncionamento ADD COLUMN Abre INTEGER NOT NULL DEFAULT 1;");

        var horarioCount = connection.ExecuteScalar<int>("SELECT COUNT(*) FROM HorarioFuncionamento;");
        if (horarioCount == 0)
        {
            const string seedHorarios = """
                INSERT INTO HorarioFuncionamento (TipoDia, HoraAbertura, HoraFechamento)
                VALUES 
                    ('DiasUteis', '08:00', '18:00'),
                    ('Sabado', '08:00', '13:00'),
                    ('Domingo', '08:00', '12:00');
                """;
            connection.Execute(seedHorarios);
        }
    }
}
