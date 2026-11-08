using Escala5x2.App.Data;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") 
                       ?? "Data Source=escala.db";

builder.Services.AddSingleton<IDbConnectionFactory>(new DbConnectionFactory(connectionString));

var app = builder.Build();

DatabaseInitializer.Initialize(connectionString);

app.MapGet("/", () => Results.Ok(new { message = "Escala5x2 API running", status = "healthy" }));

app.Run();

public partial class Program { }
