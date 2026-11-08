using Escala5x2.App.Data;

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

var app = builder.Build();

DatabaseInitializer.Initialize(connectionString);

app.MapGet("/", () => Results.Ok(new { message = "Escala5x2 API running", status = "healthy" }));

app.Run();

public partial class Program { }
