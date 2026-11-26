using Escala5x2.App.Data;
using Escala5x2.App.Models;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Escala5x2.Tests.DataTests;

public class RepositoryCrudTests : IDisposable
{
    private readonly string _dbPath;
    private readonly string _connectionString;
    private readonly IDbConnectionFactory _connectionFactory;

    public RepositoryCrudTests()
    {
        _dbPath = Path.Combine(Path.GetTempPath(), $"escala_crud_test_{Guid.NewGuid():N}.db");
        _connectionString = $"Data Source={_dbPath};Foreign Keys=True;";
        DatabaseInitializer.Initialize(_connectionString);
        _connectionFactory = new DbConnectionFactory(_connectionString);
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
                // Ignore cleanup lock
            }
        }
    }

    [Fact]
    public async Task SetorRepository_ShouldPerformCrudOperations()
    {
        var repo = new SetorRepository(_connectionFactory);

        // 1. Add
        var setor = new Setor
        {
            Nome = "Balcão",
            MaxFolgasSimultaneas = 2
        };
        var id = await repo.AddAsync(setor);
        Assert.True(id > 0);

        // 2. GetById
        var fetched = await repo.GetByIdAsync(id);
        Assert.NotNull(fetched);
        Assert.Equal("Balcão", fetched.Nome);
        Assert.Equal(2, fetched.MaxFolgasSimultaneas);

        // 3. Update
        fetched.Nome = "Balcão e Atendimento";
        fetched.MaxFolgasSimultaneas = 1;
        var updated = await repo.UpdateAsync(fetched);
        Assert.True(updated);

        var fetchedAfterUpdate = await repo.GetByIdAsync(id);
        Assert.NotNull(fetchedAfterUpdate);
        Assert.Equal("Balcão e Atendimento", fetchedAfterUpdate.Nome);
        Assert.Equal(1, fetchedAfterUpdate.MaxFolgasSimultaneas);

        // 4. GetAll
        var all = await repo.GetAllAsync();
        Assert.Contains(all, s => s.Id == id && s.Nome == "Balcão e Atendimento");

        // 5. Delete
        var deleted = await repo.DeleteAsync(id);
        Assert.True(deleted);

        var fetchedAfterDelete = await repo.GetByIdAsync(id);
        Assert.Null(fetchedAfterDelete);
    }

    [Fact]
    public async Task ColaboradorRepository_ShouldPerformCrud_AndRespectForeignKeys()
    {
        var setorRepo = new SetorRepository(_connectionFactory);
        var turnoRepo = new TurnoRepository(_connectionFactory);
        var colabRepo = new ColaboradorRepository(_connectionFactory);

        // Create Setor and Turno
        var setorId = await setorRepo.AddAsync(new Setor { Nome = "Cozinha", MaxFolgasSimultaneas = 1 });
        var turnoId = await turnoRepo.AddAsync(new Turno
        {
            Nome = "Manhã",
            TipoDia = "Semana",
            Entrada = "08:00",
            Saida = "16:20",
            IntervaloMinutos = 60,
            CargaHoraria = 7.33
        });

        // 1. Add valid Colaborador
        var colab = new Colaborador
        {
            SetorId = setorId,
            TurnoPadraoId = turnoId,
            Nome = "Maria Silva",
            Matricula = "MAT-001",
            Telefone = "11999998888",
            DiaFolgaFixo1 = 1,
            DiaFolgaFixo2 = 2,
            Ativo = true
        };
        var colabId = await colabRepo.AddAsync(colab);
        Assert.True(colabId > 0);

        // 2. Verify Foreign Key constraint is enforced on invalid SetorId
        var invalidColab = new Colaborador
        {
            SetorId = 999999, // Non-existent SetorId
            Nome = "Fantasma",
            Ativo = true
        };
        await Assert.ThrowsAsync<SqliteException>(async () =>
        {
            await colabRepo.AddAsync(invalidColab);
        });

        // 3. GetById
        var fetched = await colabRepo.GetByIdAsync(colabId);
        Assert.NotNull(fetched);
        Assert.Equal("Maria Silva", fetched.Nome);
        Assert.Equal(setorId, fetched.SetorId);
        Assert.Equal(turnoId, fetched.TurnoPadraoId);
        Assert.Equal(1, fetched.DiaFolgaFixo1);
        Assert.Equal(2, fetched.DiaFolgaFixo2);
        Assert.True(fetched.Ativo);

        // 4. Update
        fetched.Telefone = "11888887777";
        fetched.Ativo = false;
        var updated = await colabRepo.UpdateAsync(fetched);
        Assert.True(updated);

        var fetchedAfterUpdate = await colabRepo.GetByIdAsync(colabId);
        Assert.NotNull(fetchedAfterUpdate);
        Assert.Equal("11888887777", fetchedAfterUpdate.Telefone);
        Assert.False(fetchedAfterUpdate.Ativo);

        // 5. Filter GetAll by Active
        var allWithInactive = await colabRepo.GetAllAsync(apenasAtivos: false);
        Assert.Contains(allWithInactive, c => c.Id == colabId);

        var allOnlyActive = await colabRepo.GetAllAsync(apenasAtivos: true);
        Assert.DoesNotContain(allOnlyActive, c => c.Id == colabId);

        // 6. GetBySetorId
        var bySetor = await colabRepo.GetBySetorIdAsync(setorId);
        Assert.Contains(bySetor, c => c.Id == colabId);

        // 7. Delete
        var deleted = await colabRepo.DeleteAsync(colabId);
        Assert.True(deleted);

        var fetchedAfterDelete = await colabRepo.GetByIdAsync(colabId);
        Assert.Null(fetchedAfterDelete);
    }

    [Fact]
    public async Task FreelancerRepository_ShouldPerformCrudOperations()
    {
        var setorRepo = new SetorRepository(_connectionFactory);
        var freeRepo = new FreelancerRepository(_connectionFactory);

        var setorId = await setorRepo.AddAsync(new Setor { Nome = "Caixa", MaxFolgasSimultaneas = 1 });

        // 1. Add
        var freelancer = new Freelancer
        {
            Nome = "Carlos Freelance",
            Telefone = "11977776666",
            SetorAptidaoId = setorId,
            ValorDiaria = 150.50m
        };
        var freeId = await freeRepo.AddAsync(freelancer);
        Assert.True(freeId > 0);

        // 2. GetById
        var fetched = await freeRepo.GetByIdAsync(freeId);
        Assert.NotNull(fetched);
        Assert.Equal("Carlos Freelance", fetched.Nome);
        Assert.Equal(150.50m, fetched.ValorDiaria);
        Assert.Equal(setorId, fetched.SetorAptidaoId);

        // 3. Update
        fetched.ValorDiaria = 180.00m;
        var updated = await freeRepo.UpdateAsync(fetched);
        Assert.True(updated);

        var fetchedAfterUpdate = await freeRepo.GetByIdAsync(freeId);
        Assert.NotNull(fetchedAfterUpdate);
        Assert.Equal(180.00m, fetchedAfterUpdate.ValorDiaria);

        // 4. GetAll
        var all = await freeRepo.GetAllAsync();
        Assert.Contains(all, f => f.Id == freeId && f.ValorDiaria == 180.00m);

        // 5. Delete
        var deleted = await freeRepo.DeleteAsync(freeId);
        Assert.True(deleted);

        var fetchedAfterDelete = await freeRepo.GetByIdAsync(freeId);
        Assert.Null(fetchedAfterDelete);
    }

    [Fact]
    public async Task EmpresaRepository_ShouldSaveAndRetrieveEmpresa()
    {
        var repo = new EmpresaRepository(_connectionFactory);

        var empresa = new Empresa
        {
            Nome = "Padaria Central",
            Segmento = "Padaria e Confeitaria",
            Telefone = "1133334444",
            LogoUrl = "/images/logo.png"
        };

        var id = await repo.SaveAsync(empresa);
        Assert.True(id > 0);

        var fetched = await repo.GetAsync();
        Assert.NotNull(fetched);
        Assert.Equal("Padaria Central", fetched.Nome);
        Assert.Equal("Padaria e Confeitaria", fetched.Segmento);

        // Update existing empresa
        fetched.Nome = "Padaria Central Ltda";
        var updatedId = await repo.SaveAsync(fetched);
        Assert.Equal(id, updatedId);

        var fetchedUpdated = await repo.GetAsync();
        Assert.NotNull(fetchedUpdated);
        Assert.Equal("Padaria Central Ltda", fetchedUpdated.Nome);
    }

    [Fact]
    public async Task HorarioFuncionamentoRepository_ShouldRetrieveAndAllowUpdate()
    {
        var repo = new HorarioFuncionamentoRepository(_connectionFactory);

        var horarios = (await repo.GetAllAsync()).ToList();
        Assert.NotEmpty(horarios);

        var diasUteis = horarios.First(h => h.TipoDia == "DiasUteis");
        diasUteis.HoraFechamento = "19:00";

        var updated = await repo.UpdateAsync(diasUteis);
        Assert.True(updated);

        var fetched = await repo.GetByIdAsync(diasUteis.Id);
        Assert.NotNull(fetched);
        Assert.Equal("19:00", fetched.HoraFechamento);
    }

    [Fact]
    public async Task FeriadoRepository_ShouldPerformCrudOperations()
    {
        var repo = new FeriadoRepository(_connectionFactory);

        var feriado = new Feriado
        {
            Data = "2026-11-15",
            Descricao = "Proclamação da República",
            AbreEstabelecimento = false
        };

        var id = await repo.AddAsync(feriado);
        Assert.True(id > 0);

        var byMonth = await repo.GetByAnoMesAsync(2026, 11);
        Assert.Contains(byMonth, f => f.Id == id && f.Data == "2026-11-15");

        feriado.Id = id;
        feriado.AbreEstabelecimento = true;
        var updated = await repo.UpdateAsync(feriado);
        Assert.True(updated);

        var fetched = await repo.GetByIdAsync(id);
        Assert.NotNull(fetched);
        Assert.True(fetched.AbreEstabelecimento);

        var deleted = await repo.DeleteAsync(id);
        Assert.True(deleted);

        var fetchedAfterDelete = await repo.GetByIdAsync(id);
        Assert.Null(fetchedAfterDelete);
    }

    [Fact]
    public async Task TurnoRepository_ShouldPerformCrud_WithSabadoFields()
    {
        var repo = new TurnoRepository(_connectionFactory);

        var turno = new Turno
        {
            Nome = "Integral Comercial",
            TipoDia = "Semana",
            Entrada = "08:00",
            Saida = "17:00",
            IntervaloMinutos = 60,
            CargaHoraria = 8.0,
            PossuiHorarioSabado = true,
            EntradaSabado = "08:00",
            SaidaSabado = "12:00",
            IntervaloSabadoMinutos = 0,
            CargaHorariaSabado = 4.0
        };

        // 1. Add
        var id = await repo.AddAsync(turno);
        Assert.True(id > 0);

        // 2. GetById
        var fetched = await repo.GetByIdAsync(id);
        Assert.NotNull(fetched);
        Assert.Equal("Integral Comercial", fetched.Nome);
        Assert.Equal(8.0, fetched.CargaHoraria);
        Assert.True(fetched.PossuiHorarioSabado);
        Assert.Equal("08:00", fetched.EntradaSabado);
        Assert.Equal("12:00", fetched.SaidaSabado);
        Assert.Equal(4.0, fetched.CargaHorariaSabado);

        // 3. Update
        fetched.Nome = "Integral Comercial Reduzido";
        fetched.Entrada = "09:00";
        fetched.RecalcularCargaHoraria();
        var updated = await repo.UpdateAsync(fetched);
        Assert.True(updated);

        var fetchedAfterUpdate = await repo.GetByIdAsync(id);
        Assert.NotNull(fetchedAfterUpdate);
        Assert.Equal("Integral Comercial Reduzido", fetchedAfterUpdate.Nome);
        Assert.Equal("09:00", fetchedAfterUpdate.Entrada);
        Assert.Equal(7.0, fetchedAfterUpdate.CargaHoraria);
        Assert.True(fetchedAfterUpdate.PossuiHorarioSabado);

        // 4. GetAll
        var all = await repo.GetAllAsync();
        Assert.Contains(all, t => t.Id == id && t.PossuiHorarioSabado);

        // 5. Delete
        var deleted = await repo.DeleteAsync(id);
        Assert.True(deleted);
    }

    [Fact]
    public async Task EscalaRepository_ShouldCreateEscalaMes_AndManageDiasAndFreelancerAllocation()
    {
        var setorRepo = new SetorRepository(_connectionFactory);
        var turnoRepo = new TurnoRepository(_connectionFactory);
        var colabRepo = new ColaboradorRepository(_connectionFactory);
        var freeRepo = new FreelancerRepository(_connectionFactory);
        var escalaRepo = new EscalaRepository(_connectionFactory);

        var setorId = await setorRepo.AddAsync(new Setor { Nome = "Operação", MaxFolgasSimultaneas = 1 });
        var turnoId = await turnoRepo.AddAsync(new Turno
        {
            Nome = "Geral",
            TipoDia = "Semana",
            Entrada = "08:00",
            Saida = "17:00",
            IntervaloMinutos = 60,
            CargaHoraria = 8.0
        });
        var colabId = await colabRepo.AddAsync(new Colaborador
        {
            Nome = "João Santos",
            SetorId = setorId,
            TurnoPadraoId = turnoId
        });
        var freeId = await freeRepo.AddAsync(new Freelancer
        {
            Nome = "Diogo Freelancer",
            ValorDiaria = 120m
        });

        // 1. Create EscalaMes
        var escalaMes = new EscalaMes
        {
            Ano = 2026,
            Mes = 11,
            DataCriacao = "2026-11-01T00:00:00",
            Status = "Rascunho"
        };
        var escalaMesId = await escalaRepo.CreateEscalaMesAsync(escalaMes);
        Assert.True(escalaMesId > 0);

        // 2. Add Dias
        var dias = new List<EscalaDia>
        {
            new()
            {
                EscalaMesId = escalaMesId,
                ColaboradorId = colabId,
                Data = "2026-11-01",
                Tipo = "Trabalho",
                TurnoId = turnoId
            },
            new()
            {
                EscalaMesId = escalaMesId,
                ColaboradorId = colabId,
                Data = "2026-11-02",
                Tipo = "Folga"
            }
        };
        var insertedDias = await escalaRepo.AddDiasAsync(dias);
        Assert.Equal(2, insertedDias);

        // 3. Get dias
        var fetchedDias = (await escalaRepo.GetDiasByEscalaMesIdAsync(escalaMesId)).ToList();
        Assert.Equal(2, fetchedDias.Count);

        var dia1 = fetchedDias.First(d => d.Data == "2026-11-01");
        Assert.Equal("Trabalho", dia1.Tipo);

        // 4. Update Dia (Manual override)
        dia1.Tipo = "Folga";
        dia1.IsManualOverride = true;
        var updated = await escalaRepo.UpdateDiaAsync(dia1);
        Assert.True(updated);

        var dia1Updated = await escalaRepo.GetDiaByIdAsync(dia1.Id);
        Assert.NotNull(dia1Updated);
        Assert.Equal("Folga", dia1Updated.Tipo);
        Assert.True(dia1Updated.IsManualOverride);

        // 5. Alocar Freelancer
        var allocated = await escalaRepo.AlocarFreelancerAsync(dia1.Id, freeId);
        Assert.True(allocated);

        var diaWithFreelancer = await escalaRepo.GetDiaByIdAsync(dia1.Id);
        Assert.NotNull(diaWithFreelancer);
        Assert.Equal(freeId, diaWithFreelancer.FreelancerId);

        // 6. Update EscalaMes Status
        var statusUpdated = await escalaRepo.UpdateEscalaMesStatusAsync(escalaMesId, "Publicada");
        Assert.True(statusUpdated);

        var escalaUpdated = await escalaRepo.GetEscalaMesByIdAsync(escalaMesId);
        Assert.NotNull(escalaUpdated);
        Assert.Equal("Publicada", escalaUpdated.Status);

        // 7. Delete EscalaMes and verify Cascade Delete on EscalaDia
        var deleted = await escalaRepo.DeleteEscalaMesAsync(escalaMesId);
        Assert.True(deleted);

        var escalaDeleted = await escalaRepo.GetEscalaMesByIdAsync(escalaMesId);
        Assert.Null(escalaDeleted);

        var diasRemaining = await escalaRepo.GetDiasByEscalaMesIdAsync(escalaMesId);
        Assert.Empty(diasRemaining);
    }

    [Fact]
    public void DependencyInjection_ShouldResolveAllRepositories()
    {
        var services = new Microsoft.Extensions.DependencyInjection.ServiceCollection();
        services.AddSingleton<IDbConnectionFactory>(_connectionFactory);
        services.AddScoped<IEmpresaRepository, EmpresaRepository>();
        services.AddScoped<IHorarioFuncionamentoRepository, HorarioFuncionamentoRepository>();
        services.AddScoped<ISetorRepository, SetorRepository>();
        services.AddScoped<ITurnoRepository, TurnoRepository>();
        services.AddScoped<IColaboradorRepository, ColaboradorRepository>();
        services.AddScoped<IFeriadoRepository, FeriadoRepository>();
        services.AddScoped<IFreelancerRepository, FreelancerRepository>();
        services.AddScoped<IEscalaRepository, EscalaRepository>();

        var provider = services.BuildServiceProvider();

        Assert.NotNull(provider.GetService<IEmpresaRepository>());
        Assert.NotNull(provider.GetService<IHorarioFuncionamentoRepository>());
        Assert.NotNull(provider.GetService<ISetorRepository>());
        Assert.NotNull(provider.GetService<ITurnoRepository>());
        Assert.NotNull(provider.GetService<IColaboradorRepository>());
        Assert.NotNull(provider.GetService<IFeriadoRepository>());
        Assert.NotNull(provider.GetService<IFreelancerRepository>());
        Assert.NotNull(provider.GetService<IEscalaRepository>());
    }
}
