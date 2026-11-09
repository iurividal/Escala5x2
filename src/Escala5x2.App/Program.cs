using System.Diagnostics;
using Escala5x2.App.Data;
using Escala5x2.App.Endpoints;
using Escala5x2.App.Services;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;

var baseDir = AppDomain.CurrentDomain.BaseDirectory;
var wwwRootDir = Path.Combine(baseDir, "wwwroot");

var options = new WebApplicationOptions
{
    Args = args,
    ContentRootPath = baseDir,
    WebRootPath = Directory.Exists(wwwRootDir) ? wwwRootDir : null
};

var builder = WebApplication.CreateBuilder(options);

var defaultDbPath = Path.Combine(baseDir, "escala.db");
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") 
                       ?? $"Data Source={defaultDbPath};Foreign Keys=True;";

builder.Services.AddSingleton<IDbConnectionFactory>(new DbConnectionFactory(connectionString));
builder.Services.AddScoped<IEmpresaRepository, EmpresaRepository>();
builder.Services.AddScoped<IHorarioFuncionamentoRepository, HorarioFuncionamentoRepository>();
builder.Services.AddScoped<ISetorRepository, SetorRepository>();
builder.Services.AddScoped<ITurnoRepository, TurnoRepository>();
builder.Services.AddScoped<IColaboradorRepository, ColaboradorRepository>();
builder.Services.AddScoped<IFeriadoRepository, FeriadoRepository>();
builder.Services.AddScoped<IFreelancerRepository, FreelancerRepository>();
builder.Services.AddScoped<IEscalaRepository, EscalaRepository>();
builder.Services.AddScoped<IEscalaFreelancerRepository, EscalaFreelancerRepository>();
builder.Services.AddScoped<IScaleGenerationEngine, ScaleGenerationEngine>();

var app = builder.Build();

DatabaseInitializer.Initialize(connectionString);

app.UseDefaultFiles();
app.UseStaticFiles();

app.MapGet("/health", () => Results.Ok(new { message = "EscalaLab API running", status = "healthy" }));
app.MapApiEndpoints();

app.Lifetime.ApplicationStarted.Register(() =>
{
    var server = app.Services.GetService<IServer>();
    var noBrowserArg = args.Any(a => string.Equals(a, "--no-browser", StringComparison.OrdinalIgnoreCase));
    var isTestingEnv = string.Equals(Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT"), "Testing", StringComparison.OrdinalIgnoreCase)
                       || string.Equals(app.Environment.EnvironmentName, "Testing", StringComparison.OrdinalIgnoreCase)
                       || !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("CI"))
                       || server?.GetType().FullName?.Contains("Test") == true
                       || AppDomain.CurrentDomain.GetAssemblies().Any(a => a.GetName().Name?.StartsWith("testhost", StringComparison.OrdinalIgnoreCase) == true);

    if (noBrowserArg || isTestingEnv)
    {
        return;
    }

    var addressFeature = server?.Features.Get<IServerAddressesFeature>();
    var addresses = addressFeature?.Addresses;
    var selectedAddress = addresses?.FirstOrDefault(a => a.StartsWith("http://", StringComparison.OrdinalIgnoreCase))
                          ?? addresses?.FirstOrDefault();

    string launchUrl = "http://localhost:5000";
    if (!string.IsNullOrEmpty(selectedAddress))
    {
        if (Uri.TryCreate(selectedAddress, UriKind.Absolute, out var uri))
        {
            var host = (uri.Host is "*" or "+" or "0.0.0.0" or "[::]" or "::") ? "localhost" : uri.Host;
            launchUrl = uri.IsDefaultPort
                ? $"{uri.Scheme}://{host}"
                : $"{uri.Scheme}://{host}:{uri.Port}";
        }
        else
        {
            launchUrl = selectedAddress
                .Replace("*", "localhost")
                .Replace("+", "localhost")
                .Replace("0.0.0.0", "localhost")
                .Replace("[::]", "localhost");
        }
    }

    try
    {
        Process.Start(new ProcessStartInfo
        {
            FileName = launchUrl,
            UseShellExecute = true
        });
    }
    catch
    {
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = "cmd",
                Arguments = $"/c start {launchUrl}",
                CreateNoWindow = true,
                UseShellExecute = false
            });
        }
        catch (Exception ex)
        {
            app.Logger.LogWarning(ex, "Não foi possível abrir o navegador automaticamente: {Url}", launchUrl);
        }
    }
});

app.Run();

public partial class Program { }
