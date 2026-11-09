using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Escala5x2.App.Data;
using Escala5x2.App.Models;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Escala5x2.Tests.ApiTests;

public class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly string _dbPath;
    private readonly string _connectionString;

    public CustomWebApplicationFactory()
    {
        _dbPath = Path.Combine(Path.GetTempPath(), $"escala_api_test_{Guid.NewGuid():N}.db");
        _connectionString = $"Data Source={_dbPath};Foreign Keys=True;";
        DatabaseInitializer.Initialize(_connectionString);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(IDbConnectionFactory));
            if (descriptor != null)
            {
                services.Remove(descriptor);
            }
            services.AddSingleton<IDbConnectionFactory>(new DbConnectionFactory(_connectionString));
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        SqliteConnection.ClearAllPools();
        if (File.Exists(_dbPath))
        {
            try { File.Delete(_dbPath); } catch { }
        }
    }
}

public class ApiEndpointsTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public ApiEndpointsTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task HealthEndpoint_ShouldReturnHealthy()
    {
        var response = await _client.GetAsync("/");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var content = await response.Content.ReadAsStringAsync();
        Assert.Contains("EscalaLab", content);
    }

    [Fact]
    public async Task EndToEndFlow_EmpresaSetorColaboradoresGerarEscala_ShouldReturnSuccess()
    {
        // 1. POST /api/empresa
        var empresaPayload = new Empresa
        {
            Nome = "Padaria Central",
            Segmento = "Alimentação",
            Telefone = "11988887777"
        };
        var empResp = await _client.PostAsJsonAsync("/api/empresa", empresaPayload);
        Assert.Equal(HttpStatusCode.OK, empResp.StatusCode);

        // 2. GET /api/empresa
        var getEmpResp = await _client.GetAsync("/api/empresa");
        Assert.Equal(HttpStatusCode.OK, getEmpResp.StatusCode);
        var empresa = await getEmpResp.Content.ReadFromJsonAsync<Empresa>();
        Assert.NotNull(empresa);
        Assert.Equal("Padaria Central", empresa.Nome);

        // 3. POST /api/setores
        var setorPayload = new Setor
        {
            Nome = "Atendimento",
            MaxFolgasSimultaneas = 1
        };
        var setorResp = await _client.PostAsJsonAsync("/api/setores", setorPayload);
        Assert.Equal(HttpStatusCode.OK, setorResp.StatusCode);
        var createdSetor = await setorResp.Content.ReadFromJsonAsync<Setor>();
        Assert.NotNull(createdSetor);
        Assert.True(createdSetor.Id > 0);

        // 4. POST /api/turnos
        var turnoPayload = new Turno
        {
            Nome = "Manhã",
            TipoDia = "Semana",
            Entrada = "08:00",
            Saida = "16:00",
            IntervaloMinutos = 60,
            CargaHoraria = 7.33
        };
        var turnoResp = await _client.PostAsJsonAsync("/api/turnos", turnoPayload);
        Assert.Equal(HttpStatusCode.OK, turnoResp.StatusCode);
        var createdTurno = await turnoResp.Content.ReadFromJsonAsync<Turno>();
        Assert.NotNull(createdTurno);

        // 5. POST /api/colaboradores (3 colaboradores no setor)
        for (int i = 1; i <= 3; i++)
        {
            var colabPayload = new Colaborador
            {
                Nome = $"Colaborador {i}",
                SetorId = createdSetor.Id,
                TurnoPadraoId = createdTurno.Id,
                Ativo = true
            };
            var colabResp = await _client.PostAsJsonAsync("/api/colaboradores", colabPayload);
            Assert.Equal(HttpStatusCode.OK, colabResp.StatusCode);
        }

        // 6. POST /api/escala/gerar
        var gerarPayload = new { Ano = 2026, Mes = 11 };
        var gerarResp = await _client.PostAsJsonAsync("/api/escala/gerar", gerarPayload);
        Assert.Equal(HttpStatusCode.OK, gerarResp.StatusCode);

        var gerarJson = await gerarResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(gerarJson.GetProperty("success").GetBoolean());
        var dias = gerarJson.GetProperty("dias");
        Assert.True(dias.GetArrayLength() > 0);

        // 7. GET /api/escala/2026/11
        var getEscalaResp = await _client.GetAsync("/api/escala/2026/11");
        Assert.Equal(HttpStatusCode.OK, getEscalaResp.StatusCode);

        var getJson = await getEscalaResp.Content.ReadFromJsonAsync<JsonElement>();
        var getDias = getJson.GetProperty("dias");
        Assert.True(getDias.GetArrayLength() > 0);

        // Periodic table metadata assertion
        var firstDia = getDias[0];
        Assert.True(firstDia.TryGetProperty("sigla", out var siglaProp));
        var sigla = siglaProp.GetString();
        Assert.Contains(sigla, new[] { "Tr", "Fo", "Dm", "Fe" });
        Assert.True(firstDia.TryGetProperty("horas", out _));
        Assert.True(firstDia.TryGetProperty("corHex", out _));

        // Grouping by setor assertion
        Assert.True(getJson.TryGetProperty("setores", out var setoresProp));
        Assert.True(setoresProp.GetArrayLength() > 0);

        // 8. POST /api/escala/ajustar-dia
        int diaId = firstDia.GetProperty("id").GetInt32();
        var ajustarPayload = new
        {
            EscalaDiaId = diaId,
            Tipo = "Folga"
        };
        var ajustarResp = await _client.PostAsJsonAsync("/api/escala/ajustar-dia", ajustarPayload);
        Assert.Equal(HttpStatusCode.OK, ajustarResp.StatusCode);

        var ajustarJson = await ajustarResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(ajustarJson.GetProperty("success").GetBoolean());

        // 9. POST /api/freelancers
        var freePayload = new Freelancer
        {
            Nome = "Carlos Freelancer",
            Telefone = "11977776666",
            SetorAptidaoId = createdSetor.Id,
            ValorDiaria = 150m
        };
        var freeResp = await _client.PostAsJsonAsync("/api/freelancers", freePayload);
        Assert.Equal(HttpStatusCode.OK, freeResp.StatusCode);
        var createdFree = await freeResp.Content.ReadFromJsonAsync<Freelancer>();
        Assert.NotNull(createdFree);

        // 10. POST /api/escala/alocar-freelancer
        var alocarPayload = new
        {
            EscalaDiaId = diaId,
            FreelancerId = createdFree.Id
        };
        var alocarResp = await _client.PostAsJsonAsync("/api/escala/alocar-freelancer", alocarPayload);
        Assert.Equal(HttpStatusCode.OK, alocarResp.StatusCode);
    }

    [Fact]
    public async Task CrudEndpoints_HorariosFeriadosColaboradores_ShouldFunctionCorrectly()
    {
        // Horario
        var horario = new HorarioFuncionamento
        {
            TipoDia = "DiasUteis",
            HoraAbertura = "08:00",
            HoraFechamento = "18:00"
        };
        var hResp = await _client.PostAsJsonAsync("/api/horarios", horario);
        Assert.Equal(HttpStatusCode.OK, hResp.StatusCode);

        var getH = await _client.GetAsync("/api/horarios");
        Assert.Equal(HttpStatusCode.OK, getH.StatusCode);

        // Feriado
        var feriado = new Feriado
        {
            Data = "2026-11-15",
            Descricao = "Proclamação da República",
            AbreEstabelecimento = false
        };
        var fResp = await _client.PostAsJsonAsync("/api/feriados", feriado);
        Assert.Equal(HttpStatusCode.OK, fResp.StatusCode);
        var createdF = await fResp.Content.ReadFromJsonAsync<Feriado>();
        Assert.NotNull(createdF);

        var getF = await _client.GetAsync("/api/feriados?ano=2026&mes=11");
        Assert.Equal(HttpStatusCode.OK, getF.StatusCode);

        var delF = await _client.DeleteAsync($"/api/feriados/{createdF.Id}");
        Assert.Equal(HttpStatusCode.OK, delF.StatusCode);

        // Setor delete
        var setor = new Setor { Nome = "Cozinha", MaxFolgasSimultaneas = 1 };
        var sResp = await _client.PostAsJsonAsync("/api/setores", setor);
        var createdS = await sResp.Content.ReadFromJsonAsync<Setor>();
        var delS = await _client.DeleteAsync($"/api/setores/{createdS!.Id}");
        Assert.Equal(HttpStatusCode.OK, delS.StatusCode);

        // Turno delete
        var turno = new Turno { Nome = "Noite", TipoDia = "Semana", Entrada = "16:00", Saida = "00:00", CargaHoraria = 7.33 };
        var tResp = await _client.PostAsJsonAsync("/api/turnos", turno);
        var createdT = await tResp.Content.ReadFromJsonAsync<Turno>();
        var delT = await _client.DeleteAsync($"/api/turnos/{createdT!.Id}");
        Assert.Equal(HttpStatusCode.OK, delT.StatusCode);

        // Freelancer delete
        var free = new Freelancer { Nome = "Ana", ValorDiaria = 120m };
        var frResp = await _client.PostAsJsonAsync("/api/freelancers", free);
        Assert.Equal(HttpStatusCode.OK, frResp.StatusCode);
        var createdFr = await frResp.Content.ReadFromJsonAsync<Freelancer>();
        var delFr = await _client.DeleteAsync($"/api/freelancers/{createdFr!.Id}");
        Assert.Equal(HttpStatusCode.OK, delFr.StatusCode);

        // Colaborador and Setor delete
        var setorColab = new Setor { Nome = "Estoque", MaxFolgasSimultaneas = 1 };
        var scResp = await _client.PostAsJsonAsync("/api/setores", setorColab);
        var createdSc = await scResp.Content.ReadFromJsonAsync<Setor>();

        var colab = new Colaborador { Nome = "Lucas", SetorId = createdSc!.Id, Ativo = false };
        var cResp = await _client.PostAsJsonAsync("/api/colaboradores", colab);
        Assert.Equal(HttpStatusCode.OK, cResp.StatusCode);
        var createdC = await cResp.Content.ReadFromJsonAsync<Colaborador>();
        var delC = await _client.DeleteAsync($"/api/colaboradores/{createdC!.Id}");
        Assert.Equal(HttpStatusCode.OK, delC.StatusCode);

        var delSc = await _client.DeleteAsync($"/api/setores/{createdSc.Id}");
        Assert.Equal(HttpStatusCode.OK, delSc.StatusCode);
    }

    [Fact]
    public async Task EscalaEndpoints_ValidationAndErrorHandling_ShouldReturnAppropriateStatus()
    {
        // 1. Geração com mês inválido
        var invalidResp = await _client.PostAsJsonAsync("/api/escala/gerar", new { Ano = 2026, Mes = 13 });
        Assert.Equal(HttpStatusCode.BadRequest, invalidResp.StatusCode);

        // 2. Consulta de escala inexistente
        var notFoundResp = await _client.GetAsync("/api/escala/2099/1");
        Assert.Equal(HttpStatusCode.NotFound, notFoundResp.StatusCode);

        // 3. Ajuste de dia inexistente
        var ajustNotFound = await _client.PostAsJsonAsync("/api/escala/ajustar-dia", new { EscalaDiaId = 999999, Tipo = "Folga" });
        Assert.Equal(HttpStatusCode.NotFound, ajustNotFound.StatusCode);

        // 4. Alocação de freelancer em dia inexistente
        var alocNotFound = await _client.PostAsJsonAsync("/api/escala/alocar-freelancer", new { EscalaDiaId = 999999, FreelancerId = 1 });
        Assert.Equal(HttpStatusCode.NotFound, alocNotFound.StatusCode);
    }

    [Fact]
    public async Task AjustarDia_WhenViolatingCltOrSectorLimit_ShouldReturnWarningInValidation()
    {
        // 1. Setor e colaborador
        var setor = new Setor { Nome = "Caixa", MaxFolgasSimultaneas = 1 };
        var sResp = await _client.PostAsJsonAsync("/api/setores", setor);
        var createdS = await sResp.Content.ReadFromJsonAsync<Setor>();

        var colab = new Colaborador { Nome = "Maria Caixa", SetorId = createdS!.Id, Ativo = true };
        var cResp = await _client.PostAsJsonAsync("/api/colaboradores", colab);
        var createdC = await cResp.Content.ReadFromJsonAsync<Colaborador>();

        // 2. Gerar escala para 2027/05
        var gerarResp = await _client.PostAsJsonAsync("/api/escala/gerar", new { Ano = 2027, Mes = 5 });
        Assert.Equal(HttpStatusCode.OK, gerarResp.StatusCode);

        var getResp = await _client.GetAsync("/api/escala/2027/5");
        var json = await getResp.Content.ReadFromJsonAsync<JsonElement>();
        var dias = json.GetProperty("dias").EnumerateArray().Where(d => d.GetProperty("colaboradorId").GetInt32() == createdC!.Id).ToList();

        // Alterar todas as folgas para Trabalho para forçar violação da CLT (>6 dias)
        var folgas = dias.Where(d => d.GetProperty("tipo").GetString() == "Folga").ToList();
        Assert.NotEmpty(folgas);

        HttpResponseMessage lastAjuste = null!;
        foreach (var folga in folgas)
        {
            lastAjuste = await _client.PostAsJsonAsync("/api/escala/ajustar-dia", new
            {
                EscalaDiaId = folga.GetProperty("id").GetInt32(),
                Tipo = "Trabalho"
            });
        }

        Assert.Equal(HttpStatusCode.OK, lastAjuste.StatusCode);
        var ajusteJson = await lastAjuste.Content.ReadFromJsonAsync<JsonElement>();
        var validacao = ajusteJson.GetProperty("validacao");
        Assert.False(validacao.GetProperty("cltValido").GetBoolean());
        Assert.Contains("Aviso CLT", validacao.GetProperty("mensagem").GetString());
    }

    [Fact]
    public async Task StaticFiles_ShouldServeIndexHtml()
    {
        var response = await _client.GetAsync("/index.html");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var content = await response.Content.ReadAsStringAsync();
        Assert.Contains("EscalaLab", content);
        Assert.Contains("El<sup>26</sup>", content);
    }

    [Fact]
    public async Task DeleteTurno_ComColaboradorVinculado_DeveRetornarBadRequestComMensagemAmigavel()
    {
        var setor = new Setor { Nome = "Caixa Loja", MaxFolgasSimultaneas = 1 };
        var sResp = await _client.PostAsJsonAsync("/api/setores", setor);
        var createdS = await sResp.Content.ReadFromJsonAsync<Setor>();

        var turno = new Turno { Nome = "Turno Teste", Entrada = "08:00", Saida = "17:00", CargaHoraria = 8.0 };
        var tResp = await _client.PostAsJsonAsync("/api/turnos", turno);
        var createdT = await tResp.Content.ReadFromJsonAsync<Turno>();

        var colab = new Colaborador { Nome = "Maria", SetorId = createdS!.Id, TurnoPadraoId = createdT!.Id };
        await _client.PostAsJsonAsync("/api/colaboradores", colab);

        // Tentativa de excluir turno vinculado
        var delResp = await _client.DeleteAsync($"/api/turnos/{createdT.Id}");
        Assert.Equal(HttpStatusCode.BadRequest, delResp.StatusCode);
        var errContent = await delResp.Content.ReadAsStringAsync();
        Assert.Contains("Não é possível excluir o turno pois existem", errContent);
    }

    [Fact]
    public async Task AjustarDia_ComAfastamentoEDocumento_DevePersistirERetornarDocumento()
    {
        var setor = new Setor { Nome = "Geral", MaxFolgasSimultaneas = 2 };
        var sResp = await _client.PostAsJsonAsync("/api/setores", setor);
        var createdS = await sResp.Content.ReadFromJsonAsync<Setor>();

        var colab = new Colaborador { Nome = "Carlos", SetorId = createdS!.Id };
        var cResp = await _client.PostAsJsonAsync("/api/colaboradores", colab);
        var createdC = await cResp.Content.ReadFromJsonAsync<Colaborador>();

        // Gerar escala
        var gResp = await _client.PostAsJsonAsync("/api/escala/gerar", new { Ano = 2026, Mes = 7 });
        Assert.Equal(HttpStatusCode.OK, gResp.StatusCode);

        // Download do documento e validação
        var escalaDoc = await _client.GetFromJsonAsync<System.Text.Json.JsonDocument>("/api/escala/2026/7");
        var primeiroDiaId = escalaDoc!.RootElement.GetProperty("dias")[0].GetProperty("id").GetInt32();

        // Anexar documento simulado base64
        string rawText = "Atestado Medico Simulado - 3 dias de repouso";
        string fakeBase64 = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(rawText));

        var ajusteResp = await _client.PostAsJsonAsync("/api/escala/ajustar-dia", new
        {
            EscalaDiaId = primeiroDiaId,
            Tipo = "Afastamento",
            MotivoAfastamento = "Atestado Médico",
            DetalheAfastamento = "Gripe e repouso",
            DocumentoNome = "atestado_carlos.txt",
            DocumentoBase64 = fakeBase64
        });
        Assert.Equal(HttpStatusCode.OK, ajusteResp.StatusCode);

        // Download do documento
        var docResp = await _client.GetAsync($"/api/escala/documento/{primeiroDiaId}");
        Assert.Equal(HttpStatusCode.OK, docResp.StatusCode);
        var docContent = await docResp.Content.ReadAsStringAsync();
        Assert.Equal(rawText, docContent);
    }

    [Fact]
    public async Task Afastamento_QuandoAtingeLimiteFolgasESemFreelance_DeveGerarAlertaDesfalque()
    {
        // 1. Criar Setor com limite de 1 folga
        var setor = new Setor { Nome = "Padaria", MaxFolgasSimultaneas = 1 };
        var sResp = await _client.PostAsJsonAsync("/api/setores", setor);
        var createdS = await sResp.Content.ReadFromJsonAsync<Setor>();

        // 2. Criar 2 colaboradores
        var colab1 = new Colaborador { Nome = "Ana", SetorId = createdS!.Id };
        var c1Resp = await _client.PostAsJsonAsync("/api/colaboradores", colab1);
        var createdC1 = await c1Resp.Content.ReadFromJsonAsync<Colaborador>();

        var colab2 = new Colaborador { Nome = "Beto", SetorId = createdS.Id };
        var c2Resp = await _client.PostAsJsonAsync("/api/colaboradores", colab2);
        var createdC2 = await c2Resp.Content.ReadFromJsonAsync<Colaborador>();

        // 3. Gerar escala para Outubro/2026
        var gResp = await _client.PostAsJsonAsync("/api/escala/gerar", new { Ano = 2026, Mes = 10 });
        Assert.Equal(HttpStatusCode.OK, gResp.StatusCode);

        // 4. Obter escala
        var escalaDoc = await _client.GetFromJsonAsync<System.Text.Json.JsonDocument>("/api/escala/2026/10");
        var dias = escalaDoc!.RootElement.GetProperty("dias").EnumerateArray().ToList();

        // Encontrar um dia onde Ana está de folga e Beto trabalhando
        string targetData = "";
        int diaBetoId = 0;
        foreach (var d in dias.Where(x => x.GetProperty("colaboradorId").GetInt32() == createdC1!.Id))
        {
            if (d.GetProperty("tipo").GetString() == "Folga")
            {
                var dt = d.GetProperty("data").GetString()!;
                var dBeto = dias.FirstOrDefault(x => x.GetProperty("colaboradorId").GetInt32() == createdC2!.Id && x.GetProperty("data").GetString() == dt);
                if (dBeto.ValueKind != System.Text.Json.JsonValueKind.Undefined && dBeto.GetProperty("tipo").GetString() == "Trabalho")
                {
                    targetData = dt;
                    diaBetoId = dBeto.GetProperty("id").GetInt32();
                    break;
                }
            }
        }

        Assert.NotEmpty(targetData);
        Assert.True(diaBetoId > 0);

        // 5. Ajustar Beto para Afastamento (atestado) sem freelancer
        var ajResp = await _client.PostAsJsonAsync("/api/escala/ajustar-dia", new
        {
            EscalaDiaId = diaBetoId,
            Tipo = "Afastamento",
            MotivoAfastamento = "Atestado Médico"
        });
        Assert.Equal(HttpStatusCode.OK, ajResp.StatusCode);

        // 6. Consultar a escala e verificar que o alerta de desfalque foi gerado para targetData
        var escalaAtualizada = await _client.GetFromJsonAsync<System.Text.Json.JsonDocument>("/api/escala/2026/10");
        var alertas = escalaAtualizada!.RootElement.GetProperty("alertas").EnumerateArray().ToList();

        var alertaAfastamento = alertas.FirstOrDefault(a => 
            a.GetProperty("data").GetString() == targetData && 
            a.GetProperty("setorId").GetInt32() == createdS.Id);

        Assert.True(alertaAfastamento.ValueKind != System.Text.Json.JsonValueKind.Undefined, 
            $"Deveria ter gerado alerta de desfalque para a data {targetData} com afastamento sem cobertura e folga no teto.");

        Assert.Contains("afastamento", alertaAfastamento.GetProperty("mensagem").GetString()!.ToLower());

        // 7. Criar e alocar freelancer para cobrir o Beto
        var free = new Freelancer { Nome = "Freelance Apoio", SetorAptidaoId = createdS.Id, ValorDiaria = 120 };
        var fResp = await _client.PostAsJsonAsync("/api/freelancers", free);
        var createdFree = await fResp.Content.ReadFromJsonAsync<Freelancer>();

        var alocarResp = await _client.PostAsJsonAsync("/api/escala/alocar-freelancer", new
        {
            EscalaDiaId = diaBetoId,
            FreelancerId = createdFree!.Id
        });
        Assert.Equal(HttpStatusCode.OK, alocarResp.StatusCode);

        // 8. O alerta para targetData deve desaparecer
        var escalaComFree = await _client.GetFromJsonAsync<System.Text.Json.JsonDocument>("/api/escala/2026/10");
        var alertasComFree = escalaComFree!.RootElement.GetProperty("alertas").EnumerateArray().ToList();
        var alertaAposFree = alertasComFree.FirstOrDefault(a => 
            a.GetProperty("data").GetString() == targetData && 
            a.GetProperty("setorId").GetInt32() == createdS.Id);

        Assert.True(alertaAposFree.ValueKind == System.Text.Json.JsonValueKind.Undefined,
            "Alerta de desfalque deveria sumir após alocação do freelancer de cobertura.");
    }

    [Fact]
    public async Task ReforcoFreelancer_AdicionarEListar_DeveExibirReforcoComSucesso()
    {
        var setor = new Setor { Nome = "Cozinha Reforço", MaxFolgasSimultaneas = 2 };
        var sResp = await _client.PostAsJsonAsync("/api/setores", setor);
        var createdS = await sResp.Content.ReadFromJsonAsync<Setor>();

        var colab = new Colaborador { Nome = "Cozinheiro 1", SetorId = createdS!.Id };
        await _client.PostAsJsonAsync("/api/colaboradores", colab);

        var free = new Freelancer { Nome = "Chef Apoio", SetorAptidaoId = createdS.Id, ValorDiaria = 200 };
        var fResp = await _client.PostAsJsonAsync("/api/freelancers", free);
        var createdF = await fResp.Content.ReadFromJsonAsync<Freelancer>();

        // Gerar escala para Dezembro 2026
        var gResp = await _client.PostAsJsonAsync("/api/escala/gerar", new { Ano = 2026, Mes = 12 });
        Assert.Equal(HttpStatusCode.OK, gResp.StatusCode);

        var escalaDoc = await _client.GetFromJsonAsync<System.Text.Json.JsonDocument>("/api/escala/2026/12");
        var escalaMesId = escalaDoc!.RootElement.GetProperty("escalaMes").GetProperty("id").GetInt32();

        // 1. Adicionar Reforço no sábado 2026-12-19
        var reforcoPayload = new EscalaFreelancer
        {
            EscalaMesId = escalaMesId,
            SetorId = createdS.Id,
            FreelancerId = createdF!.Id,
            Data = "2026-12-19",
            Observacoes = "Pico de Natal"
        };

        var addResp = await _client.PostAsJsonAsync("/api/escala/reforco", reforcoPayload);
        Assert.Equal(HttpStatusCode.OK, addResp.StatusCode);

        // 2. Consultar escala e verificar que o reforço aparece
        var escalaComReforco = await _client.GetFromJsonAsync<System.Text.Json.JsonDocument>("/api/escala/2026/12");
        var reforcos = escalaComReforco!.RootElement.GetProperty("reforcos").EnumerateArray().ToList();
        var rf = reforcos.FirstOrDefault(r => r.GetProperty("data").GetString() == "2026-12-19");
        Assert.True(rf.ValueKind != System.Text.Json.JsonValueKind.Undefined);
        Assert.Equal("Chef Apoio", rf.GetProperty("freelancerNome").GetString());

        int rfId = rf.GetProperty("id").GetInt32();

        // 3. Excluir reforço
        var delResp = await _client.DeleteAsync($"/api/escala/reforco/{rfId}");
        Assert.Equal(HttpStatusCode.OK, delResp.StatusCode);

        var escalaPosDel = await _client.GetFromJsonAsync<System.Text.Json.JsonDocument>("/api/escala/2026/12");
        var reforcosPosDel = escalaPosDel!.RootElement.GetProperty("reforcos").EnumerateArray().ToList();
        Assert.DoesNotContain(reforcosPosDel, r => r.GetProperty("id").GetInt32() == rfId);
    }

    [Fact]
    public async Task StaticFiles_ShouldServeCssStyles()
    {
        var response = await _client.GetAsync("/css/styles.css");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var content = await response.Content.ReadAsStringAsync();
        Assert.Contains("--color-tr", content);
        Assert.Contains("@media print", content);
    }

    [Fact]
    public async Task StaticFiles_ShouldServeJsApp()
    {
        var response = await _client.GetAsync("/js/app.js");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var content = await response.Content.ReadAsStringAsync();
        Assert.Contains("renderScaleGrid", content);
        Assert.Contains("ajustar-dia", content);
    }
}
