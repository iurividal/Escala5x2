using Escala5x2.App.Data;
using Escala5x2.App.Endpoints;
using Escala5x2.App.Services;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") 
                       ?? "Data Source=escala.db;Foreign Keys=True;";

builder.Services.AddSingleton<IDbConnectionFactory>(new DbConnectionFactory(connectionString));
builder.Services.AddScoped<IEmpresaRepository, EmpresaRepository>();
builder.Services.AddScoped<IHorarioFuncionamentoRepository, HorarioFuncionamentoRepository>();
builder.Services.AddScoped<ISetorRepository, SetorRepository>();
builder.Services.AddScoped<ITurnoRepository, TurnoRepository>();
builder.Services.AddScoped<IColaboradorRepository, ColaboradorRepository>();
builder.Services.AddScoped<IFeriadoRepository, FeriadoRepository>();
builder.Services.AddScoped<IFreelancerRepository, FreelancerRepository>();
builder.Services.AddScoped<IEscalaRepository, EscalaRepository>();
builder.Services.AddScoped<IScaleGenerationEngine, ScaleGenerationEngine>();

var app = builder.Build();

DatabaseInitializer.Initialize(connectionString);

app.UseDefaultFiles();
app.UseStaticFiles();

app.MapGet("/health", () => Results.Ok(new { message = "Escala5x2 API running", status = "healthy" }));
app.MapApiEndpoints();

app.Run();

public partial class Program { }
