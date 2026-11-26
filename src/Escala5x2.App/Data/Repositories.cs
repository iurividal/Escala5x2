using System.Data;
using Dapper;
using Escala5x2.App.Models;

namespace Escala5x2.App.Data;

// --- Interfaces ---

public interface IEmpresaRepository
{
    Task<Empresa?> GetAsync();
    Task<int> SaveAsync(Empresa empresa);
}

public interface IHorarioFuncionamentoRepository
{
    Task<IEnumerable<HorarioFuncionamento>> GetAllAsync();
    Task<HorarioFuncionamento?> GetByIdAsync(int id);
    Task<int> AddAsync(HorarioFuncionamento horario);
    Task<bool> UpdateAsync(HorarioFuncionamento horario);
    Task<bool> DeleteAsync(int id);
}

public interface ISetorRepository
{
    Task<IEnumerable<Setor>> GetAllAsync();
    Task<Setor?> GetByIdAsync(int id);
    Task<int> AddAsync(Setor setor);
    Task<bool> UpdateAsync(Setor setor);
    Task<bool> DeleteAsync(int id);
}

public interface ITurnoRepository
{
    Task<IEnumerable<Turno>> GetAllAsync();
    Task<Turno?> GetByIdAsync(int id);
    Task<int> AddAsync(Turno turno);
    Task<bool> UpdateAsync(Turno turno);
    Task<bool> DeleteAsync(int id);
}

public interface IColaboradorRepository
{
    Task<IEnumerable<Colaborador>> GetAllAsync(bool apenasAtivos = false);
    Task<IEnumerable<Colaborador>> GetBySetorIdAsync(int setorId);
    Task<Colaborador?> GetByIdAsync(int id);
    Task<int> AddAsync(Colaborador colaborador);
    Task<bool> UpdateAsync(Colaborador colaborador);
    Task<bool> DeleteAsync(int id);
}

public interface IFeriadoRepository
{
    Task<IEnumerable<Feriado>> GetAllAsync();
    Task<IEnumerable<Feriado>> GetByAnoMesAsync(int ano, int mes);
    Task<Feriado?> GetByIdAsync(int id);
    Task<int> AddAsync(Feriado feriado);
    Task<bool> UpdateAsync(Feriado feriado);
    Task<bool> DeleteAsync(int id);
}

public interface IFreelancerRepository
{
    Task<IEnumerable<Freelancer>> GetAllAsync();
    Task<Freelancer?> GetByIdAsync(int id);
    Task<int> AddAsync(Freelancer freelancer);
    Task<bool> UpdateAsync(Freelancer freelancer);
    Task<bool> DeleteAsync(int id);
}

public interface IEscalaRepository
{
    Task<IEnumerable<EscalaMes>> GetAllEscalasAsync();
    Task<EscalaMes?> GetEscalaMesAsync(int ano, int mes);
    Task<EscalaMes?> GetEscalaMesByIdAsync(int id);
    Task<int> CreateEscalaMesAsync(EscalaMes escalaMes);
    Task<bool> UpdateEscalaMesStatusAsync(int id, string status);
    Task<bool> DeleteEscalaMesAsync(int id);
    Task<IEnumerable<EscalaDia>> GetDiasByEscalaMesIdAsync(int escalaMesId);
    Task<EscalaDia?> GetDiaByIdAsync(int id);
    Task<int> AddDiasAsync(IEnumerable<EscalaDia> dias);
    Task<bool> UpdateDiaAsync(EscalaDia dia);
    Task<bool> DeleteDiasByEscalaMesIdAsync(int escalaMesId);
    Task<bool> AlocarFreelancerAsync(int escalaDiaId, int? freelancerId);
}

// --- Implementations ---

public class EmpresaRepository : IEmpresaRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public EmpresaRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<Empresa?> GetAsync()
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = "SELECT Id, Nome, Segmento, Telefone, LogoUrl FROM Empresa LIMIT 1;";
        return await connection.QueryFirstOrDefaultAsync<Empresa>(sql);
    }

    public async Task<int> SaveAsync(Empresa empresa)
    {
        using var connection = _connectionFactory.CreateConnection();
        if (empresa.Id > 0)
        {
            const string updateSql = """
                UPDATE Empresa 
                SET Nome = @Nome, Segmento = @Segmento, Telefone = @Telefone, LogoUrl = @LogoUrl
                WHERE Id = @Id;
                """;
            await connection.ExecuteAsync(updateSql, empresa);
            return empresa.Id;
        }

        var existing = await GetAsync();
        if (existing != null)
        {
            empresa.Id = existing.Id;
            const string updateExistingSql = """
                UPDATE Empresa 
                SET Nome = @Nome, Segmento = @Segmento, Telefone = @Telefone, LogoUrl = @LogoUrl
                WHERE Id = @Id;
                """;
            await connection.ExecuteAsync(updateExistingSql, empresa);
            return existing.Id;
        }

        const string insertSql = """
            INSERT INTO Empresa (Nome, Segmento, Telefone, LogoUrl)
            VALUES (@Nome, @Segmento, @Telefone, @LogoUrl);
            SELECT last_insert_rowid();
            """;
        var id = await connection.ExecuteScalarAsync<int>(insertSql, empresa);
        empresa.Id = id;
        return id;
    }
}

public class HorarioFuncionamentoRepository : IHorarioFuncionamentoRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public HorarioFuncionamentoRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<IEnumerable<HorarioFuncionamento>> GetAllAsync()
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = "SELECT Id, TipoDia, HoraAbertura, HoraFechamento, Abre FROM HorarioFuncionamento ORDER BY Id;";
        return await connection.QueryAsync<HorarioFuncionamento>(sql);
    }

    public async Task<HorarioFuncionamento?> GetByIdAsync(int id)
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = "SELECT Id, TipoDia, HoraAbertura, HoraFechamento, Abre FROM HorarioFuncionamento WHERE Id = @Id;";
        return await connection.QueryFirstOrDefaultAsync<HorarioFuncionamento>(sql, new { Id = id });
    }

    public async Task<int> AddAsync(HorarioFuncionamento horario)
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = """
            INSERT INTO HorarioFuncionamento (TipoDia, HoraAbertura, HoraFechamento, Abre)
            VALUES (@TipoDia, @HoraAbertura, @HoraFechamento, @Abre);
            SELECT last_insert_rowid();
            """;
        var id = await connection.ExecuteScalarAsync<int>(sql, horario);
        horario.Id = id;
        return id;
    }

    public async Task<bool> UpdateAsync(HorarioFuncionamento horario)
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = """
            UPDATE HorarioFuncionamento
            SET TipoDia = @TipoDia, HoraAbertura = @HoraAbertura, HoraFechamento = @HoraFechamento, Abre = @Abre
            WHERE Id = @Id;
            """;
        var rows = await connection.ExecuteAsync(sql, horario);
        return rows > 0;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = "DELETE FROM HorarioFuncionamento WHERE Id = @Id;";
        var rows = await connection.ExecuteAsync(sql, new { Id = id });
        return rows > 0;
    }
}

public class SetorRepository : ISetorRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public SetorRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<IEnumerable<Setor>> GetAllAsync()
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = "SELECT Id, Nome, MaxFolgasSimultaneas, DiasEvitarFolga FROM Setor ORDER BY Nome;";
        return await connection.QueryAsync<Setor>(sql);
    }

    public async Task<Setor?> GetByIdAsync(int id)
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = "SELECT Id, Nome, MaxFolgasSimultaneas, DiasEvitarFolga FROM Setor WHERE Id = @Id;";
        return await connection.QueryFirstOrDefaultAsync<Setor>(sql, new { Id = id });
    }

    public async Task<int> AddAsync(Setor setor)
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = """
            INSERT INTO Setor (Nome, MaxFolgasSimultaneas, DiasEvitarFolga)
            VALUES (@Nome, @MaxFolgasSimultaneas, @DiasEvitarFolga);
            SELECT last_insert_rowid();
            """;
        var id = await connection.ExecuteScalarAsync<int>(sql, setor);
        setor.Id = id;
        return id;
    }

    public async Task<bool> UpdateAsync(Setor setor)
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = """
            UPDATE Setor
            SET Nome = @Nome, MaxFolgasSimultaneas = @MaxFolgasSimultaneas, DiasEvitarFolga = @DiasEvitarFolga
            WHERE Id = @Id;
            """;
        var rows = await connection.ExecuteAsync(sql, setor);
        return rows > 0;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = "DELETE FROM Setor WHERE Id = @Id;";
        var rows = await connection.ExecuteAsync(sql, new { Id = id });
        return rows > 0;
    }
}

public class TurnoRepository : ITurnoRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public TurnoRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<IEnumerable<Turno>> GetAllAsync()
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = "SELECT Id, Nome, TipoDia, Entrada, Saida, IntervaloMinutos, CargaHoraria, PossuiHorarioSabado, EntradaSabado, SaidaSabado, IntervaloSabadoMinutos, CargaHorariaSabado FROM Turno ORDER BY Nome;";
        return await connection.QueryAsync<Turno>(sql);
    }

    public async Task<Turno?> GetByIdAsync(int id)
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = "SELECT Id, Nome, TipoDia, Entrada, Saida, IntervaloMinutos, CargaHoraria, PossuiHorarioSabado, EntradaSabado, SaidaSabado, IntervaloSabadoMinutos, CargaHorariaSabado FROM Turno WHERE Id = @Id;";
        return await connection.QueryFirstOrDefaultAsync<Turno>(sql, new { Id = id });
    }

    public async Task<int> AddAsync(Turno turno)
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = """
            INSERT INTO Turno (Nome, TipoDia, Entrada, Saida, IntervaloMinutos, CargaHoraria, PossuiHorarioSabado, EntradaSabado, SaidaSabado, IntervaloSabadoMinutos, CargaHorariaSabado)
            VALUES (@Nome, @TipoDia, @Entrada, @Saida, @IntervaloMinutos, @CargaHoraria, @PossuiHorarioSabado, @EntradaSabado, @SaidaSabado, @IntervaloSabadoMinutos, @CargaHorariaSabado);
            SELECT last_insert_rowid();
            """;
        var id = await connection.ExecuteScalarAsync<int>(sql, turno);
        turno.Id = id;
        return id;
    }

    public async Task<bool> UpdateAsync(Turno turno)
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = """
            UPDATE Turno
            SET Nome = @Nome, TipoDia = @TipoDia, Entrada = @Entrada, Saida = @Saida, 
                IntervaloMinutos = @IntervaloMinutos, CargaHoraria = @CargaHoraria,
                PossuiHorarioSabado = @PossuiHorarioSabado, EntradaSabado = @EntradaSabado,
                SaidaSabado = @SaidaSabado, IntervaloSabadoMinutos = @IntervaloSabadoMinutos,
                CargaHorariaSabado = @CargaHorariaSabado
            WHERE Id = @Id;
            """;
        var rows = await connection.ExecuteAsync(sql, turno);
        return rows > 0;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = "DELETE FROM Turno WHERE Id = @Id;";
        var rows = await connection.ExecuteAsync(sql, new { Id = id });
        return rows > 0;
    }
}

public class ColaboradorRepository : IColaboradorRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public ColaboradorRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<IEnumerable<Colaborador>> GetAllAsync(bool apenasAtivos = false)
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = """
            SELECT c.Id, c.SetorId, c.TurnoPadraoId, c.Nome, c.Matricula, c.Telefone, c.Ativo,
                   c.DiaFolgaFixo1, c.DiaFolgaFixo2,
                   s.Nome AS SetorNome, t.Nome AS TurnoPadraoNome
            FROM Colaborador c
            LEFT JOIN Setor s ON c.SetorId = s.Id
            LEFT JOIN Turno t ON c.TurnoPadraoId = t.Id
            WHERE (@ApenasAtivos = 0 OR c.Ativo = 1)
            ORDER BY c.Nome;
            """;
        return await connection.QueryAsync<Colaborador>(sql, new { ApenasAtivos = apenasAtivos ? 1 : 0 });
    }

    public async Task<IEnumerable<Colaborador>> GetBySetorIdAsync(int setorId)
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = """
            SELECT c.Id, c.SetorId, c.TurnoPadraoId, c.Nome, c.Matricula, c.Telefone, c.Ativo,
                   c.DiaFolgaFixo1, c.DiaFolgaFixo2,
                   s.Nome AS SetorNome, t.Nome AS TurnoPadraoNome
            FROM Colaborador c
            LEFT JOIN Setor s ON c.SetorId = s.Id
            LEFT JOIN Turno t ON c.TurnoPadraoId = t.Id
            WHERE c.SetorId = @SetorId
            ORDER BY c.Nome;
            """;
        return await connection.QueryAsync<Colaborador>(sql, new { SetorId = setorId });
    }

    public async Task<Colaborador?> GetByIdAsync(int id)
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = """
            SELECT c.Id, c.SetorId, c.TurnoPadraoId, c.Nome, c.Matricula, c.Telefone, c.Ativo,
                   c.DiaFolgaFixo1, c.DiaFolgaFixo2,
                   s.Nome AS SetorNome, t.Nome AS TurnoPadraoNome
            FROM Colaborador c
            LEFT JOIN Setor s ON c.SetorId = s.Id
            LEFT JOIN Turno t ON c.TurnoPadraoId = t.Id
            WHERE c.Id = @Id;
            """;
        return await connection.QueryFirstOrDefaultAsync<Colaborador>(sql, new { Id = id });
    }

    public async Task<int> AddAsync(Colaborador colaborador)
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = """
            INSERT INTO Colaborador (SetorId, TurnoPadraoId, Nome, Matricula, Telefone, Ativo, DiaFolgaFixo1, DiaFolgaFixo2)
            VALUES (@SetorId, @TurnoPadraoId, @Nome, @Matricula, @Telefone, @Ativo, @DiaFolgaFixo1, @DiaFolgaFixo2);
            SELECT last_insert_rowid();
            """;
        var id = await connection.ExecuteScalarAsync<int>(sql, colaborador);
        colaborador.Id = id;
        return id;
    }

    public async Task<bool> UpdateAsync(Colaborador colaborador)
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = """
            UPDATE Colaborador
            SET SetorId = @SetorId, TurnoPadraoId = @TurnoPadraoId, Nome = @Nome, 
                Matricula = @Matricula, Telefone = @Telefone, Ativo = @Ativo,
                DiaFolgaFixo1 = @DiaFolgaFixo1, DiaFolgaFixo2 = @DiaFolgaFixo2
            WHERE Id = @Id;
            """;
        var rows = await connection.ExecuteAsync(sql, colaborador);
        return rows > 0;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = "DELETE FROM Colaborador WHERE Id = @Id;";
        var rows = await connection.ExecuteAsync(sql, new { Id = id });
        return rows > 0;
    }
}

public class FeriadoRepository : IFeriadoRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public FeriadoRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<IEnumerable<Feriado>> GetAllAsync()
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = "SELECT Id, Data, Descricao, AbreEstabelecimento FROM Feriado ORDER BY Data;";
        return await connection.QueryAsync<Feriado>(sql);
    }

    public async Task<IEnumerable<Feriado>> GetByAnoMesAsync(int ano, int mes)
    {
        using var connection = _connectionFactory.CreateConnection();
        var prefix = $"{ano:D4}-{mes:D2}%";
        const string sql = "SELECT Id, Data, Descricao, AbreEstabelecimento FROM Feriado WHERE Data LIKE @Prefix ORDER BY Data;";
        return await connection.QueryAsync<Feriado>(sql, new { Prefix = prefix });
    }

    public async Task<Feriado?> GetByIdAsync(int id)
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = "SELECT Id, Data, Descricao, AbreEstabelecimento FROM Feriado WHERE Id = @Id;";
        return await connection.QueryFirstOrDefaultAsync<Feriado>(sql, new { Id = id });
    }

    public async Task<int> AddAsync(Feriado feriado)
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = """
            INSERT INTO Feriado (Data, Descricao, AbreEstabelecimento)
            VALUES (@Data, @Descricao, @AbreEstabelecimento);
            SELECT last_insert_rowid();
            """;
        var id = await connection.ExecuteScalarAsync<int>(sql, feriado);
        feriado.Id = id;
        return id;
    }

    public async Task<bool> UpdateAsync(Feriado feriado)
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = """
            UPDATE Feriado
            SET Data = @Data, Descricao = @Descricao, AbreEstabelecimento = @AbreEstabelecimento
            WHERE Id = @Id;
            """;
        var rows = await connection.ExecuteAsync(sql, feriado);
        return rows > 0;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = "DELETE FROM Feriado WHERE Id = @Id;";
        var rows = await connection.ExecuteAsync(sql, new { Id = id });
        return rows > 0;
    }
}

public class FreelancerRepository : IFreelancerRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public FreelancerRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<IEnumerable<Freelancer>> GetAllAsync()
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = """
            SELECT f.Id, f.Nome, f.Telefone, f.SetorAptidaoId, f.ValorDiaria,
                   s.Nome AS SetorAptidaoNome
            FROM Freelancer f
            LEFT JOIN Setor s ON f.SetorAptidaoId = s.Id
            ORDER BY f.Nome;
            """;
        return await connection.QueryAsync<Freelancer>(sql);
    }

    public async Task<Freelancer?> GetByIdAsync(int id)
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = """
            SELECT f.Id, f.Nome, f.Telefone, f.SetorAptidaoId, f.ValorDiaria,
                   s.Nome AS SetorAptidaoNome
            FROM Freelancer f
            LEFT JOIN Setor s ON f.SetorAptidaoId = s.Id
            WHERE f.Id = @Id;
            """;
        return await connection.QueryFirstOrDefaultAsync<Freelancer>(sql, new { Id = id });
    }

    public async Task<int> AddAsync(Freelancer freelancer)
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = """
            INSERT INTO Freelancer (Nome, Telefone, SetorAptidaoId, ValorDiaria)
            VALUES (@Nome, @Telefone, @SetorAptidaoId, @ValorDiaria);
            SELECT last_insert_rowid();
            """;
        var id = await connection.ExecuteScalarAsync<int>(sql, freelancer);
        freelancer.Id = id;
        return id;
    }

    public async Task<bool> UpdateAsync(Freelancer freelancer)
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = """
            UPDATE Freelancer
            SET Nome = @Nome, Telefone = @Telefone, SetorAptidaoId = @SetorAptidaoId, ValorDiaria = @ValorDiaria
            WHERE Id = @Id;
            """;
        var rows = await connection.ExecuteAsync(sql, freelancer);
        return rows > 0;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = "DELETE FROM Freelancer WHERE Id = @Id;";
        var rows = await connection.ExecuteAsync(sql, new { Id = id });
        return rows > 0;
    }
}

public class EscalaRepository : IEscalaRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public EscalaRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<IEnumerable<EscalaMes>> GetAllEscalasAsync()
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = "SELECT Id, Ano, Mes, DataCriacao, Status FROM EscalaMes ORDER BY Ano DESC, Mes DESC;";
        return await connection.QueryAsync<EscalaMes>(sql);
    }

    public async Task<EscalaMes?> GetEscalaMesAsync(int ano, int mes)
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = "SELECT Id, Ano, Mes, DataCriacao, Status FROM EscalaMes WHERE Ano = @Ano AND Mes = @Mes LIMIT 1;";
        return await connection.QueryFirstOrDefaultAsync<EscalaMes>(sql, new { Ano = ano, Mes = mes });
    }

    public async Task<EscalaMes?> GetEscalaMesByIdAsync(int id)
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = "SELECT Id, Ano, Mes, DataCriacao, Status FROM EscalaMes WHERE Id = @Id;";
        return await connection.QueryFirstOrDefaultAsync<EscalaMes>(sql, new { Id = id });
    }

    public async Task<int> CreateEscalaMesAsync(EscalaMes escalaMes)
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = """
            INSERT INTO EscalaMes (Ano, Mes, DataCriacao, Status)
            VALUES (@Ano, @Mes, @DataCriacao, @Status);
            SELECT last_insert_rowid();
            """;
        var id = await connection.ExecuteScalarAsync<int>(sql, escalaMes);
        escalaMes.Id = id;
        return id;
    }

    public async Task<bool> UpdateEscalaMesStatusAsync(int id, string status)
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = "UPDATE EscalaMes SET Status = @Status WHERE Id = @Id;";
        var rows = await connection.ExecuteAsync(sql, new { Id = id, Status = status });
        return rows > 0;
    }

    public async Task<bool> DeleteEscalaMesAsync(int id)
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = "DELETE FROM EscalaMes WHERE Id = @Id;";
        var rows = await connection.ExecuteAsync(sql, new { Id = id });
        return rows > 0;
    }

    public async Task<IEnumerable<EscalaDia>> GetDiasByEscalaMesIdAsync(int escalaMesId)
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = """
            SELECT d.Id, d.EscalaMesId, d.ColaboradorId, d.Data, d.Tipo, d.TurnoId, d.FreelancerId, d.IsManualOverride,
                   d.MotivoAfastamento, d.DetalheAfastamento, d.DocumentoNome, d.DocumentoBase64,
                   c.Nome AS ColaboradorNome, t.Nome AS TurnoNome, f.Nome AS FreelancerNome
            FROM EscalaDia d
            LEFT JOIN Colaborador c ON d.ColaboradorId = c.Id
            LEFT JOIN Turno t ON d.TurnoId = t.Id
            LEFT JOIN Freelancer f ON d.FreelancerId = f.Id
            WHERE d.EscalaMesId = @EscalaMesId
            ORDER BY d.Data, c.Nome;
            """;
        return await connection.QueryAsync<EscalaDia>(sql, new { EscalaMesId = escalaMesId });
    }

    public async Task<EscalaDia?> GetDiaByIdAsync(int id)
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = """
            SELECT d.Id, d.EscalaMesId, d.ColaboradorId, d.Data, d.Tipo, d.TurnoId, d.FreelancerId, d.IsManualOverride,
                   d.MotivoAfastamento, d.DetalheAfastamento, d.DocumentoNome, d.DocumentoBase64,
                   c.Nome AS ColaboradorNome, t.Nome AS TurnoNome, f.Nome AS FreelancerNome
            FROM EscalaDia d
            LEFT JOIN Colaborador c ON d.ColaboradorId = c.Id
            LEFT JOIN Turno t ON d.TurnoId = t.Id
            LEFT JOIN Freelancer f ON d.FreelancerId = f.Id
            WHERE d.Id = @Id;
            """;
        return await connection.QueryFirstOrDefaultAsync<EscalaDia>(sql, new { Id = id });
    }

    public async Task<int> AddDiasAsync(IEnumerable<EscalaDia> dias)
    {
        using var connection = _connectionFactory.CreateConnection();
        connection.Open();
        using var transaction = connection.BeginTransaction();
        const string sql = """
            INSERT INTO EscalaDia (EscalaMesId, ColaboradorId, Data, Tipo, TurnoId, FreelancerId, IsManualOverride,
                                   MotivoAfastamento, DetalheAfastamento, DocumentoNome, DocumentoBase64)
            VALUES (@EscalaMesId, @ColaboradorId, @Data, @Tipo, @TurnoId, @FreelancerId, @IsManualOverride,
                    @MotivoAfastamento, @DetalheAfastamento, @DocumentoNome, @DocumentoBase64);
            """;
        var count = await connection.ExecuteAsync(sql, dias, transaction);
        transaction.Commit();
        return count;
    }

    public async Task<bool> UpdateDiaAsync(EscalaDia dia)
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = """
            UPDATE EscalaDia
            SET Tipo = @Tipo, TurnoId = @TurnoId, FreelancerId = @FreelancerId, IsManualOverride = @IsManualOverride,
                MotivoAfastamento = @MotivoAfastamento, DetalheAfastamento = @DetalheAfastamento,
                DocumentoNome = @DocumentoNome, DocumentoBase64 = @DocumentoBase64
            WHERE Id = @Id;
            """;
        var rows = await connection.ExecuteAsync(sql, dia);
        return rows > 0;
    }

    public async Task<bool> DeleteDiasByEscalaMesIdAsync(int escalaMesId)
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = "DELETE FROM EscalaDia WHERE EscalaMesId = @EscalaMesId;";
        var rows = await connection.ExecuteAsync(sql, new { EscalaMesId = escalaMesId });
        return rows > 0;
    }

    public async Task<bool> AlocarFreelancerAsync(int escalaDiaId, int? freelancerId)
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = """
            UPDATE EscalaDia
            SET FreelancerId = @FreelancerId
            WHERE Id = @EscalaDiaId;
            """;
        var rows = await connection.ExecuteAsync(sql, new { EscalaDiaId = escalaDiaId, FreelancerId = freelancerId });
        return rows > 0;
    }
}

public interface IEscalaFreelancerRepository
{
    Task<IEnumerable<EscalaFreelancer>> GetByEscalaMesIdAsync(int escalaMesId);
    Task<EscalaFreelancer?> GetByIdAsync(int id);
    Task<int> AddAsync(EscalaFreelancer reforco);
    Task<bool> DeleteAsync(int id);
    Task<bool> DeleteByEscalaMesIdAsync(int escalaMesId);
}

public class EscalaFreelancerRepository : IEscalaFreelancerRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public EscalaFreelancerRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<IEnumerable<EscalaFreelancer>> GetByEscalaMesIdAsync(int escalaMesId)
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = """
            SELECT ef.Id, ef.EscalaMesId, ef.SetorId, ef.FreelancerId, ef.Data, ef.TurnoId, ef.Observacoes,
                   f.Nome AS FreelancerNome, f.Telefone AS FreelancerTelefone, f.ValorDiaria,
                   s.Nome AS SetorNome, t.Nome AS TurnoNome
            FROM EscalaFreelancer ef
            LEFT JOIN Freelancer f ON ef.FreelancerId = f.Id
            LEFT JOIN Setor s ON ef.SetorId = s.Id
            LEFT JOIN Turno t ON ef.TurnoId = t.Id
            WHERE ef.EscalaMesId = @EscalaMesId
            ORDER BY ef.Data, f.Nome;
            """;
        return await connection.QueryAsync<EscalaFreelancer>(sql, new { EscalaMesId = escalaMesId });
    }

    public async Task<EscalaFreelancer?> GetByIdAsync(int id)
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = """
            SELECT ef.Id, ef.EscalaMesId, ef.SetorId, ef.FreelancerId, ef.Data, ef.TurnoId, ef.Observacoes,
                   f.Nome AS FreelancerNome, f.Telefone AS FreelancerTelefone, f.ValorDiaria,
                   s.Nome AS SetorNome, t.Nome AS TurnoNome
            FROM EscalaFreelancer ef
            LEFT JOIN Freelancer f ON ef.FreelancerId = f.Id
            LEFT JOIN Setor s ON ef.SetorId = s.Id
            LEFT JOIN Turno t ON ef.TurnoId = t.Id
            WHERE ef.Id = @Id;
            """;
        return await connection.QueryFirstOrDefaultAsync<EscalaFreelancer>(sql, new { Id = id });
    }

    public async Task<int> AddAsync(EscalaFreelancer reforco)
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = """
            INSERT INTO EscalaFreelancer (EscalaMesId, SetorId, FreelancerId, Data, TurnoId, Observacoes)
            VALUES (@EscalaMesId, @SetorId, @FreelancerId, @Data, @TurnoId, @Observacoes);
            SELECT last_insert_rowid();
            """;
        var id = await connection.ExecuteScalarAsync<int>(sql, reforco);
        reforco.Id = id;
        return id;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = "DELETE FROM EscalaFreelancer WHERE Id = @Id;";
        var rows = await connection.ExecuteAsync(sql, new { Id = id });
        return rows > 0;
    }

    public async Task<bool> DeleteByEscalaMesIdAsync(int escalaMesId)
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = "DELETE FROM EscalaFreelancer WHERE EscalaMesId = @EscalaMesId;";
        var rows = await connection.ExecuteAsync(sql, new { EscalaMesId = escalaMesId });
        return rows > 0;
    }
}
