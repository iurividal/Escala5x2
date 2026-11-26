using Escala5x2.App.Models;
using Escala5x2.App.Services;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Escala5x2.Tests.EngineTests;

public class ScaleGenerationEngineTests
{
    private readonly IScaleGenerationEngine _engine = new ScaleGenerationEngine();

    [Fact]
    public void FolgaFixaDomingo_DeveConcederFolgaEmTodosOsDomingosDoMes()
    {
        var setor = new Setor { Id = 1, Nome = "Balcão", MaxFolgasSimultaneas = 1 };
        var colabs = new List<Colaborador>
        {
            // Colaborador com folga fixa no Domingo (0)
            new() { Id = 1, Nome = "Marcos", SetorId = 1, DiaFolgaFixo1 = 0 },
            new() { Id = 2, Nome = "Paula", SetorId = 1 }
        };

        var request = new ScaleGenerationRequest
        {
            Ano = 2026,
            Mes = 11, // Novembro 2026: Domingos são 1, 8, 15, 22, 29
            Setores = new List<Setor> { setor },
            Colaboradores = colabs
        };

        var result = _engine.GenerateMonthScale(request);

        Assert.NotNull(result);
        var diasMarcos = result.Dias.Where(d => d.ColaboradorId == 1).ToList();
        var domingos = diasMarcos.Where(d => DateTime.Parse(d.Data).DayOfWeek == DayOfWeek.Sunday).ToList();

        Assert.Equal(5, domingos.Count);
        foreach (var d in domingos)
        {
            Assert.Equal("Folga", d.Tipo);
        }
    }

    [Fact]
    public void TurnoComHorarioSabado_TrabalhoNoSabadoDeveRefletirHorarioDiferenciado()
    {
        var setor = new Setor { Id = 1, Nome = "Vendas", MaxFolgasSimultaneas = 1 };
        var turno = new Turno
        {
            Id = 10,
            Nome = "Comercial",
            Entrada = "08:00",
            Saida = "17:00",
            CargaHoraria = 8.0,
            PossuiHorarioSabado = true,
            EntradaSabado = "08:00",
            SaidaSabado = "12:00",
            IntervaloSabadoMinutos = 0,
            CargaHorariaSabado = 4.0
        };

        var colabs = new List<Colaborador>
        {
            new() { Id = 1, Nome = "Joana", SetorId = 1, TurnoPadraoId = 10, DiaFolgaFixo1 = 1, DiaFolgaFixo2 = 2 } // Folga seg/ter
        };

        var request = new ScaleGenerationRequest
        {
            Ano = 2026,
            Mes = 11,
            Setores = new List<Setor> { setor },
            Turnos = new List<Turno> { turno },
            Colaboradores = colabs
        };

        var result = _engine.GenerateMonthScale(request);

        Assert.NotNull(result);
        var sabadosJoanaTrabalho = result.Dias
            .Where(d => d.ColaboradorId == 1 && DateTime.Parse(d.Data).DayOfWeek == DayOfWeek.Saturday && d.Tipo == "Trabalho")
            .ToList();

        Assert.NotEmpty(sabadosJoanaTrabalho);
        foreach (var sab in sabadosJoanaTrabalho)
        {
            Assert.Contains("Sáb: 08:00-12:00", sab.TurnoNome);
        }
    }

    [Fact]
    public void RegraClt6Dias_NenhumColaboradorTrabalhaMaisDe6DiasSeguidosEmJanelaDe7Dias()
    {
        var setor = new Setor { Id = 1, Nome = "Atendimento", MaxFolgasSimultaneas = 2 };
        var colabs = new List<Colaborador>
        {
            new() { Id = 1, Nome = "Ana", SetorId = 1 },
            new() { Id = 2, Nome = "Bruno", SetorId = 1 },
            new() { Id = 3, Nome = "Carla", SetorId = 1 }
        };

        var request = new ScaleGenerationRequest
        {
            Ano = 2026,
            Mes = 11, // 30 dias
            Setores = new List<Setor> { setor },
            Colaboradores = colabs
        };

        var result = _engine.GenerateMonthScale(request);

        Assert.NotNull(result);
        Assert.NotEmpty(result.Dias);

        foreach (var colab in colabs)
        {
            var diasColab = result.Dias
                .Where(d => d.ColaboradorId == colab.Id)
                .OrderBy(d => d.Data)
                .ToList();

            Assert.Equal(30, diasColab.Count);

            // Em qualquer janela de 7 dias consecutivos, deve haver pelo menos 1 folga (max 6 dias seguidos de trabalho)
            for (int i = 0; i <= diasColab.Count - 7; i++)
            {
                var janela7Dias = diasColab.Skip(i).Take(7).ToList();
                var folgasNaJanela = janela7Dias.Count(d => d.Tipo == "Folga");
                var diasTrabalhoNaJanela = janela7Dias.Count(d => d.Tipo == "Trabalho" || d.Tipo == "FeriadoTrabalhado");

                Assert.True(folgasNaJanela >= 1, $"Colaborador {colab.Nome} na janela a partir do dia {janela7Dias.First().Data} não possui folga.");
                Assert.True(diasTrabalhoNaJanela <= 6, $"Colaborador {colab.Nome} trabalha mais de 6 dias seguidos na janela {janela7Dias.First().Data}.");
            }
        }
    }

    [Fact]
    public void RegraDomingo_TodoColaboradorTemPeloMenosUmDomingoDeFolgaNoMes()
    {
        var setor = new Setor { Id = 1, Nome = "Cozinha", MaxFolgasSimultaneas = 1 };
        var colabs = new List<Colaborador>
        {
            new() { Id = 1, Nome = "Lucas", SetorId = 1 },
            new() { Id = 2, Nome = "Mariana", SetorId = 1 },
            new() { Id = 3, Nome = "Pedro", SetorId = 1 }
        };

        var request = new ScaleGenerationRequest
        {
            Ano = 2026,
            Mes = 11, // Novembro 2026 tem domingos nos dias 1, 8, 15, 22, 29
            Setores = new List<Setor> { setor },
            Colaboradores = colabs
        };

        var result = _engine.GenerateMonthScale(request);

        Assert.NotNull(result);

        foreach (var colab in colabs)
        {
            var domingosDeFolga = result.Dias
                .Where(d => d.ColaboradorId == colab.Id && d.Tipo == "Folga")
                .Count(d => DateTime.Parse(d.Data).DayOfWeek == DayOfWeek.Sunday);

            Assert.True(domingosDeFolga >= 1, $"Colaborador {colab.Nome} não teve nenhum domingo de folga no mês.");
        }
    }

    [Fact]
    public void Proporcao5x2_CadaColaboradorAcumulaExatamenteDuasFolgasPorSemanaCheia()
    {
        var setor = new Setor { Id = 1, Nome = "Caixa", MaxFolgasSimultaneas = 2 };
        var colabs = new List<Colaborador>
        {
            new() { Id = 1, Nome = "Fernanda", SetorId = 1 },
            new() { Id = 2, Nome = "Rafael", SetorId = 1 }
        };

        var request = new ScaleGenerationRequest
        {
            Ano = 2026,
            Mes = 6, // Junho de 2026 começa na Segunda (01/06) e termina na Terça (30/06)
            Setores = new List<Setor> { setor },
            Colaboradores = colabs
        };

        var result = _engine.GenerateMonthScale(request);

        Assert.NotNull(result);

        // Semanas cheias de domingo a sábado dentro do mês de Junho
        var semanasCheias = new List<(string Inicio, string Fim)>
        {
            ("2026-06-07", "2026-06-13"),
            ("2026-06-14", "2026-06-20"),
            ("2026-06-21", "2026-06-27")
        };

        foreach (var colab in colabs)
        {
            foreach (var (inicio, fim) in semanasCheias)
            {
                var folgasNaSemana = result.Dias
                    .Where(d => d.ColaboradorId == colab.Id
                                && string.Compare(d.Data, inicio) >= 0
                                && string.Compare(d.Data, fim) <= 0
                                && d.Tipo == "Folga")
                    .Count();

                Assert.Equal(2, folgasNaSemana);
            }
        }
    }

    [Fact]
    public void DomingoDia1_ColaboradorComFolgaNoDomingo_ContabilizaDomingoENaoAcumulaTresFolgas()
    {
        var setor = new Setor { Id = 1, Nome = "Balconista", MaxFolgasSimultaneas = 2 };
        var colabs = new List<Colaborador>
        {
            new() { Id = 1, Nome = "Evilin", SetorId = 1 },
            new() { Id = 2, Nome = "Jessica", SetorId = 1 },
            new() { Id = 3, Nome = "Rosa", SetorId = 1 },
            new() { Id = 4, Nome = "Rosangela", SetorId = 1 }
        };

        var request = new ScaleGenerationRequest
        {
            Ano = 2026,
            Mes = 11, // Começa no Domingo 01/11/2026
            Setores = new List<Setor> { setor },
            Colaboradores = colabs
        };

        var result = _engine.GenerateMonthScale(request);
        Assert.NotNull(result);

        var colabComDomingoDia1 = colabs.First(c =>
            result.Dias.Any(d => d.ColaboradorId == c.Id && d.Data == "2026-11-01" && d.Tipo == "Folga"));

        // Nos primeiros 7 dias (01/11 a 07/11), deve ter exatamente 2 folgas (o domingo dia 1 + 1 dia útil)
        var folgasPrimeiros7Dias = result.Dias
            .Where(d => d.ColaboradorId == colabComDomingoDia1.Id
                        && string.Compare(d.Data, "2026-11-01") >= 0
                        && string.Compare(d.Data, "2026-11-07") <= 0
                        && d.Tipo == "Folga")
            .Count();

        Assert.Equal(2, folgasPrimeiros7Dias);

        // O dia 02/11 (segunda) NÃO deve ser folga se o colaborador folgou no domingo 01/11
        var dia2 = result.Dias.First(d => d.ColaboradorId == colabComDomingoDia1.Id && d.Data == "2026-11-02");
        Assert.Equal("Trabalho", dia2.Tipo);

        // O total de folgas no mês deve ser equilibrado (8 a 9 folgas para mês de 30 dias com 5 domingos)
        var totalFolgasMes = result.Dias
            .Count(d => d.ColaboradorId == colabComDomingoDia1.Id && d.Tipo == "Folga");
        Assert.True(totalFolgasMes is 8 or 9, $"Esperado 8 ou 9 folgas no mês, mas obteve {totalFolgasMes}.");
    }

    [Fact]
    public void AlertaDesfalque_GeraAlertaQuandoFolgasExcedemMaxFolgasSimultaneas()
    {
        var setor = new Setor { Id = 1, Nome = "Bar", MaxFolgasSimultaneas = 1 };
        var colabs = new List<Colaborador>
        {
            new() { Id = 1, Nome = "Colab 1", SetorId = 1 },
            new() { Id = 2, Nome = "Colab 2", SetorId = 1 }
        };

        // Ambos trabalharam os últimos 6 dias do mês anterior, forçando folga obrigatória no dia 01/11 para não violar CLT
        var historico = new List<HistoricoDiaAnterior>
        {
            new(1, "2026-10-26", "Trabalho"),
            new(1, "2026-10-27", "Trabalho"),
            new(1, "2026-10-28", "Trabalho"),
            new(1, "2026-10-29", "Trabalho"),
            new(1, "2026-10-30", "Trabalho"),
            new(1, "2026-10-31", "Trabalho"),

            new(2, "2026-10-26", "Trabalho"),
            new(2, "2026-10-27", "Trabalho"),
            new(2, "2026-10-28", "Trabalho"),
            new(2, "2026-10-29", "Trabalho"),
            new(2, "2026-10-30", "Trabalho"),
            new(2, "2026-10-31", "Trabalho")
        };

        var request = new ScaleGenerationRequest
        {
            Ano = 2026,
            Mes = 11,
            Setores = new List<Setor> { setor },
            Colaboradores = colabs,
            HistoricoDiasAnteriores = historico
        };

        var result = _engine.GenerateMonthScale(request);

        Assert.NotNull(result);
        Assert.NotEmpty(result.Alertas);

        var alertaDia1 = result.Alertas.FirstOrDefault(a => a.SetorId == setor.Id && a.Data == "2026-11-01");
        Assert.NotNull(alertaDia1);
        Assert.Equal(2, alertaDia1.FolgasCount);
        Assert.Equal(1, alertaDia1.MaxPermitido);
        Assert.Equal(1, alertaDia1.FreelancersNecessarios);
    }

    [Fact]
    public void ContinuidadeEntreMeses_ProgramaFolgaAntesDo3oDiaQuandoTrabalhou4DiasNoMesAnterior()
    {
        var setor = new Setor { Id = 1, Nome = "Recepção", MaxFolgasSimultaneas = 2 };
        var colab = new Colaborador { Id = 1, Nome = "Marcos", SetorId = 1 };

        // Colaborador trabalhou os últimos 4 dias do mês anterior
        var historico = new List<HistoricoDiaAnterior>
        {
            new(1, "2026-10-28", "Trabalho"),
            new(1, "2026-10-29", "Trabalho"),
            new(1, "2026-10-30", "Trabalho"),
            new(1, "2026-10-31", "Trabalho")
        };

        var request = new ScaleGenerationRequest
        {
            Ano = 2026,
            Mes = 11,
            Setores = new List<Setor> { setor },
            Colaboradores = new List<Colaborador> { colab },
            HistoricoDiasAnteriores = historico
        };

        var result = _engine.GenerateMonthScale(request);

        Assert.NotNull(result);
        var dias = result.Dias
            .Where(d => d.ColaboradorId == colab.Id)
            .OrderBy(d => d.Data)
            .ToList();

        // O novo mês programa folga antes do 3º dia (no dia 1 ou dia 2) para não ultrapassar 6 dias seguidos
        var primeiraFolga = dias.FirstOrDefault(d => d.Tipo == "Folga");
        Assert.NotNull(primeiraFolga);

        var diaPrimeiraFolga = int.Parse(primeiraFolga.Data.Split('-')[2]);
        Assert.True(diaPrimeiraFolga <= 2, $"A primeira folga deveria ocorrer antes do 3º dia (dia 1 ou 2), mas ocorreu no dia {diaPrimeiraFolga}.");

        // Verifica que em nenhum momento da transição trabalhou mais de 6 dias seguidos
        var todosOsDias = historico.Select(h => h.Tipo)
            .Concat(dias.Select(d => d.Tipo))
            .ToList();

        int streakTrabalho = 0;
        foreach (var tipo in todosOsDias)
        {
            if (tipo == "Trabalho" || tipo == "FeriadoTrabalhado")
            {
                streakTrabalho++;
                Assert.True(streakTrabalho <= 6, $"Streak de trabalho consecutivo excedeu 6 dias: atingiu {streakTrabalho}.");
            }
            else
            {
                streakTrabalho = 0;
            }
        }
    }

    [Fact]
    public void Feriados_FechadoGeraFolgaGeralESemAlerta_AbertoMarcaTrabalho()
    {
        var setor = new Setor { Id = 1, Nome = "Salão", MaxFolgasSimultaneas = 1 };
        var colabs = new List<Colaborador>
        {
            new() { Id = 1, Nome = "Colab 1", SetorId = 1 },
            new() { Id = 2, Nome = "Colab 2", SetorId = 1 }
        };

        var feriados = new List<Feriado>
        {
            new() { Data = "2026-11-02", Descricao = "Finados", AbreEstabelecimento = false },
            new() { Data = "2026-11-15", Descricao = "Proclamação", AbreEstabelecimento = true }
        };

        var request = new ScaleGenerationRequest
        {
            Ano = 2026,
            Mes = 11,
            Setores = new List<Setor> { setor },
            Colaboradores = colabs,
            Feriados = feriados
        };

        var result = _engine.GenerateMonthScale(request);

        // No feriado fechado (02/11), ambos devem folgar
        var diasFeriadoFechado = result.Dias.Where(d => d.Data == "2026-11-02").ToList();
        Assert.All(diasFeriadoFechado, d => Assert.Equal("Folga", d.Tipo));

        // Empresa fechada não gera alerta de desfalque
        Assert.DoesNotContain(result.Alertas, a => a.Data == "2026-11-02");

        // No feriado aberto (15/11), quem trabalha fica como "FeriadoTrabalhado"
        var diasFeriadoAberto = result.Dias.Where(d => d.Data == "2026-11-15").ToList();
        Assert.Contains(diasFeriadoAberto, d => d.Tipo == "FeriadoTrabalhado" || d.Tipo == "Folga");
    }

    [Theory]
    [InlineData(2023, 2, 28)] // Fevereiro ano normal
    [InlineData(2024, 2, 29)] // Fevereiro bissexto
    [InlineData(2026, 4, 30)] // Mês de 30 dias
    [InlineData(2026, 5, 31)] // Mês de 31 dias
    public void DiferentesTamanhosDeMes_GeraQuantidadeExataDeDias(int ano, int mes, int diasEsperados)
    {
        var colab = new Colaborador { Id = 1, Nome = "Teste", SetorId = 1 };
        var request = new ScaleGenerationRequest
        {
            Ano = ano,
            Mes = mes,
            Colaboradores = new List<Colaborador> { colab }
        };

        var result = _engine.GenerateMonthScale(request);

        Assert.NotNull(result);
        Assert.Equal(diasEsperados, result.Dias.Count);
    }

    [Fact]
    public void Colaborador_ComFolgaFixa_RecebeFolgaFixaEUmDomingoPorMes()
    {
        var setor = new Setor { Id = 1, Nome = "Balcão", MaxFolgasSimultaneas = 1 };
        var colab = new Colaborador 
        { 
            Id = 1, 
            Nome = "Carlos Fixo", 
            SetorId = 1,
            DiaFolgaFixo1 = 1, // Segunda-feira
            DiaFolgaFixo2 = 2  // Terça-feira
        };

        var request = new ScaleGenerationRequest
        {
            Ano = 2026,
            Mes = 11,
            Setores = new List<Setor> { setor },
            Colaboradores = new List<Colaborador> { colab }
        };

        var result = _engine.GenerateMonthScale(request);

        Assert.NotNull(result);
        var diasColab = result.Dias.Where(d => d.ColaboradorId == colab.Id).ToList();

        // Pelo menos 1 domingo de folga no mês garantido
        var domingosFolga = diasColab.Count(d => DateTime.Parse(d.Data).DayOfWeek == DayOfWeek.Sunday && (d.Tipo == "Folga" || d.Tipo == "Domingo"));
        Assert.True(domingosFolga >= 1, "Deveria ter pelo menos 1 domingo de folga.");

        // Segundas-feiras (DiaFolgaFixo1 = 1) devem ser contempladas como folga nas semanas
        var segundasFolga = diasColab.Count(d => DateTime.Parse(d.Data).DayOfWeek == DayOfWeek.Monday && (d.Tipo == "Folga" || d.Tipo == "Domingo"));
        Assert.True(segundasFolga >= 3, $"Deveria ter a maior parte das segundas como folga fixa (recebeu {segundasFolga}).");
    }

    [Fact]
    public void Setor_ComDiasEvitarFolga_EvitaFolgasAutomaticasNosDiasDePico()
    {
        // Setor com pico de movimento na Quarta (3), Sexta (5) e Sábado (6)
        var setor = new Setor 
        { 
            Id = 1, 
            Nome = "Pizzaria", 
            MaxFolgasSimultaneas = 1,
            DiasEvitarFolga = "3,5,6" 
        };
        var colab = new Colaborador { Id = 1, Nome = "Pizzaiolo", SetorId = 1 };

        var request = new ScaleGenerationRequest
        {
            Ano = 2026,
            Mes = 11,
            Setores = new List<Setor> { setor },
            Colaboradores = new List<Colaborador> { colab }
        };

        var result = _engine.GenerateMonthScale(request);

        Assert.NotNull(result);
        var folgas = result.Dias
            .Where(d => d.ColaboradorId == colab.Id && (d.Tipo == "Folga" || d.Tipo == "Domingo"))
            .Select(d => DateTime.Parse(d.Data).DayOfWeek)
            .ToList();

        // Não deve alocar folgas automáticas nos dias de pico (Sexta=5 ou Sábado=6), priorizando outros dias
        var folgasEmDiasDePico = folgas.Count(dow => dow == DayOfWeek.Friday || dow == DayOfWeek.Saturday);
        Assert.True(folgasEmDiasDePico == 0, $"Não deveria haver folgas alocadas na Sexta ou Sábado, mas encontrou {folgasEmDiasDePico}.");
    }

    [Fact]
    public void DependencyInjection_DeveResolverIScaleGenerationEngine()
    {
        var services = new Microsoft.Extensions.DependencyInjection.ServiceCollection();
        services.AddScoped<IScaleGenerationEngine, ScaleGenerationEngine>();

        var provider = services.BuildServiceProvider();
        var engineResolved = provider.GetService<IScaleGenerationEngine>();

        Assert.NotNull(engineResolved);
        Assert.IsType<ScaleGenerationEngine>(engineResolved);
    }
}
