namespace Escala5x2.App.Models;

public class Empresa
{
    public int Id { get; set; }
    public string Nome { get; set; } = string.Empty;
    public string? Segmento { get; set; }
    public string? Telefone { get; set; }
    public string? LogoUrl { get; set; }
}

public class HorarioFuncionamento
{
    public int Id { get; set; }
    public string TipoDia { get; set; } = string.Empty;
    public string HoraAbertura { get; set; } = string.Empty;
    public string HoraFechamento { get; set; } = string.Empty;
    public bool Abre { get; set; } = true;

    public string HorarioAbertura
    {
        get => HoraAbertura;
        set { if (string.IsNullOrWhiteSpace(HoraAbertura)) HoraAbertura = value; }
    }

    public string HorarioFechamento
    {
        get => HoraFechamento;
        set { if (string.IsNullOrWhiteSpace(HoraFechamento)) HoraFechamento = value; }
    }
}

public class Setor
{
    public int Id { get; set; }
    public string Nome { get; set; } = string.Empty;
    public int MaxFolgasSimultaneas { get; set; } = 1;
    public string? DiasEvitarFolga { get; set; } // ex: "3,5,6" (Quarta, Sexta, Sábado)
}

public class Turno
{
    public int Id { get; set; }
    public string Nome { get; set; } = string.Empty;
    public string TipoDia { get; set; } = string.Empty;
    public string Entrada { get; set; } = string.Empty;
    public string Saida { get; set; } = string.Empty;
    public int IntervaloMinutos { get; set; } = 60;
    public double CargaHoraria { get; set; }

    public bool PossuiHorarioSabado { get; set; } = false;
    public string? EntradaSabado { get; set; }
    public string? SaidaSabado { get; set; }
    public int? IntervaloSabadoMinutos { get; set; } = 0;
    public double? CargaHorariaSabado { get; set; } = 0.0;

    public string HorarioInicio
    {
        get => Entrada;
        set { if (string.IsNullOrWhiteSpace(Entrada)) Entrada = value; }
    }

    public string HorarioFim
    {
        get => Saida;
        set { if (string.IsNullOrWhiteSpace(Saida)) Saida = value; }
    }

    public void RecalcularCargaHoraria()
    {
        if (TimeSpan.TryParse(Entrada, out var t1) && TimeSpan.TryParse(Saida, out var t2))
        {
            var diff = (t2 >= t1 ? t2 - t1 : (t2 + TimeSpan.FromHours(24)) - t1) - TimeSpan.FromMinutes(IntervaloMinutos);
            if (diff.TotalHours > 0)
            {
                CargaHoraria = Math.Round(diff.TotalHours, 2);
            }
        }

        if (PossuiHorarioSabado && TimeSpan.TryParse(EntradaSabado, out var ts1) && TimeSpan.TryParse(SaidaSabado, out var ts2))
        {
            var diffSabado = (ts2 >= ts1 ? ts2 - ts1 : (ts2 + TimeSpan.FromHours(24)) - ts1) - TimeSpan.FromMinutes(IntervaloSabadoMinutos ?? 0);
            if (diffSabado.TotalHours > 0)
            {
                CargaHorariaSabado = Math.Round(diffSabado.TotalHours, 2);
            }
        }
    }
}

public class Colaborador
{
    public int Id { get; set; }
    public int SetorId { get; set; }
    public int? TurnoPadraoId { get; set; }
    public string Nome { get; set; } = string.Empty;
    public string? Matricula { get; set; }
    public string? Telefone { get; set; }
    public bool Ativo { get; set; } = true;

    // Folgas fixas semanais (1=Seg, 2=Ter, 3=Qua, 4=Qui, 5=Sex, 6=Sab, null=Rotativa)
    public int? DiaFolgaFixo1 { get; set; }
    public int? DiaFolgaFixo2 { get; set; }

    public string? SetorNome { get; set; }
    public string? TurnoPadraoNome { get; set; }
}

public class Feriado
{
    public int Id { get; set; }
    public string Data { get; set; } = string.Empty;
    public string Descricao { get; set; } = string.Empty;
    public bool AbreEstabelecimento { get; set; } = false;
}

public class Freelancer
{
    public int Id { get; set; }
    public string Nome { get; set; } = string.Empty;
    public string? Telefone { get; set; }
    public int? SetorAptidaoId { get; set; }
    public decimal ValorDiaria { get; set; } = 0.0m;

    public string? SetorAptidaoNome { get; set; }
}

public class EscalaMes
{
    public int Id { get; set; }
    public int Ano { get; set; }
    public int Mes { get; set; }
    public string DataCriacao { get; set; } = string.Empty;
    public string Status { get; set; } = "Rascunho";
}

public class EscalaDia
{
    public int Id { get; set; }
    public int EscalaMesId { get; set; }
    public int ColaboradorId { get; set; }
    public string Data { get; set; } = string.Empty;
    public string Tipo { get; set; } = "Trabalho";
    public int? TurnoId { get; set; }
    public int? FreelancerId { get; set; }
    public bool IsManualOverride { get; set; } = false;

    public string? MotivoAfastamento { get; set; }
    public string? DetalheAfastamento { get; set; }
    public string? DocumentoNome { get; set; }
    public string? DocumentoBase64 { get; set; }

    public string? ColaboradorNome { get; set; }
    public string? TurnoNome { get; set; }
    public string? FreelancerNome { get; set; }
}

public class EscalaFreelancer
{
    public int Id { get; set; }
    public int EscalaMesId { get; set; }
    public int SetorId { get; set; }
    public int FreelancerId { get; set; }
    public string Data { get; set; } = string.Empty;
    public int? TurnoId { get; set; }
    public string? Observacoes { get; set; }

    public string? FreelancerNome { get; set; }
    public string? FreelancerTelefone { get; set; }
    public decimal ValorDiaria { get; set; }
    public string? SetorNome { get; set; }
    public string? TurnoNome { get; set; }
}
