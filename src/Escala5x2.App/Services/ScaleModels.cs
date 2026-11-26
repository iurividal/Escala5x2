namespace Escala5x2.App.Services;

using Escala5x2.App.Models;

public class HistoricoDiaAnterior
{
    public int ColaboradorId { get; set; }
    public string Data { get; set; } = string.Empty;
    public string Tipo { get; set; } = "Trabalho";

    public HistoricoDiaAnterior() { }

    public HistoricoDiaAnterior(int colaboradorId, string data, string tipo = "Trabalho")
    {
        ColaboradorId = colaboradorId;
        Data = data;
        Tipo = tipo;
    }
}

public class ScaleGenerationRequest
{
    public int Ano { get; set; }
    public int Mes { get; set; }
    public int? EscalaMesId { get; set; }
    public List<Colaborador> Colaboradores { get; set; } = new();
    public List<Setor> Setores { get; set; } = new();
    public List<Turno> Turnos { get; set; } = new();
    public List<Feriado> Feriados { get; set; } = new();
    public List<HorarioFuncionamento> Horarios { get; set; } = new();
    public List<HistoricoDiaAnterior> HistoricoDiasAnteriores { get; set; } = new();
}

public class AlertaDesfalque
{
    public int SetorId { get; set; }
    public int SectorId
    {
        get => SetorId;
        set => SetorId = value;
    }
    public string? SetorNome { get; set; }
    public string Data { get; set; } = string.Empty;
    public int FolgasCount { get; set; }
    public int MaxPermitido { get; set; }
    public int FreelancersNecessarios { get; set; }
    public string Mensagem { get; set; } = string.Empty;
}

public class ScaleGenerationResult
{
    public bool Success { get; set; } = true;
    public string? Mensagem { get; set; }
    public List<EscalaDia> Dias { get; set; } = new();
    public List<EscalaDia> EscalaDias
    {
        get => Dias;
        set => Dias = value;
    }
    public List<AlertaDesfalque> Alertas { get; set; } = new();
    public List<AlertaDesfalque> AlertasDesfalque
    {
        get => Alertas;
        set => Alertas = value;
    }
}

public interface IScaleGenerationEngine
{
    ScaleGenerationResult GenerateMonthScale(ScaleGenerationRequest request);
}
