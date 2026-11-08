using System.Data;
using Dapper;
using Escala5x2.App.Data;
using Microsoft.Data.Sqlite;
using Xunit;

namespace Escala5x2.Tests.DataTests;

public class DatabaseInitializerTests : IDisposable
{
    private readonly string _dbPath;
    private readonly string _connectionString;

    public DatabaseInitializerTests()
    {
        _dbPath = Path.Combine(Path.GetTempPath(), $"escala_test_{Guid.NewGuid():N}.db");
        _connectionString = $"Data Source={_dbPath}";
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        if (File.Exists(_dbPath))
        {
            try
            {
                File.Delete(_dbPath);
            }
            catch
            {
                // Ignore cleanup lock in tests
            }
        }
    }

    [Fact]
    public void Initialize_ShouldCreateAllRequiredTables()
    {
        // Act
        DatabaseInitializer.Initialize(_connectionString);

        // Assert
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();

        var tables = connection.Query<string>(
            "SELECT name FROM sqlite_master WHERE type='table' AND name NOT LIKE 'sqlite_%';"
        ).ToList();

        var expectedTables = new[]
        {
            "Empresa",
            "HorarioFuncionamento",
            "Setor",
            "Turno",
            "Colaborador",
            "Feriado",
            "Freelancer",
            "EscalaMes",
            "EscalaDia"
        };

        foreach (var expected in expectedTables)
        {
            Assert.Contains(expected, tables);
        }
    }

    [Fact]
    public void Initialize_ShouldSeedDefaultHorariosFuncionamento_WhenEmpty()
    {
        // Act
        DatabaseInitializer.Initialize(_connectionString);

        // Assert
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();

        var horarios = connection.Query<(string TipoDia, string HoraAbertura, string HoraFechamento)>(
            "SELECT TipoDia, HoraAbertura, HoraFechamento FROM HorarioFuncionamento ORDER BY Id;"
        ).ToList();

        Assert.Equal(3, horarios.Count);
        Assert.Contains(horarios, h => h.TipoDia == "DiasUteis" && h.HoraAbertura == "08:00" && h.HoraFechamento == "18:00");
        Assert.Contains(horarios, h => h.TipoDia == "Sabado" && h.HoraAbertura == "08:00" && h.HoraFechamento == "13:00");
        Assert.Contains(horarios, h => h.TipoDia == "Domingo" && h.HoraAbertura == "08:00" && h.HoraFechamento == "12:00");
    }

    [Fact]
    public void Initialize_CalledMultipleTimes_ShouldBeIdempotent()
    {
        // Act
        DatabaseInitializer.Initialize(_connectionString);
        DatabaseInitializer.Initialize(_connectionString);

        // Assert
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();

        var count = connection.ExecuteScalar<int>("SELECT COUNT(*) FROM HorarioFuncionamento;");
        Assert.Equal(3, count);
    }

    [Fact]
    public void DbConnectionFactory_ShouldCreateOpenableConnection()
    {
        // Arrange
        DatabaseInitializer.Initialize(_connectionString);
        var factory = new DbConnectionFactory(_connectionString);

        // Act
        using var connection = factory.CreateConnection();

        // Assert
        Assert.NotNull(connection);
        connection.Open();
        Assert.Equal(ConnectionState.Open, connection.State);
    }
}
