namespace Escala5x2.App.Services;

using Escala5x2.App.Models;

/// <summary>
/// Regra única de "o estabelecimento está aberto nesta data?", compartilhada entre o motor de
/// geração de escala e o recálculo de alertas de desfalque (GET /api/escala/{ano}/{mes}).
/// Um feriado cadastrado sempre tem precedência sobre o padrão semanal — permite tanto fechar um
/// dia normalmente aberto quanto abrir excepcionalmente um dia normalmente fechado. Na ausência de
/// feriado, o padrão semanal de Horário de Funcionamento decide.
/// </summary>
public static class CalendarioFuncionamento
{
    public static Dictionary<string, HorarioFuncionamento> BuildHorariosMap(IEnumerable<HorarioFuncionamento> horarios)
    {
        // GroupBy em vez de ToDictionary: não há garantia de unicidade de TipoDia no cadastro,
        // então em caso de duplicidade prevalece o registro mais recente (maior Id).
        return horarios
            .GroupBy(h => h.TipoDia, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(h => h.Id).First(), StringComparer.OrdinalIgnoreCase);
    }

    public static bool EhDiaAberto(
        DateTime data,
        IReadOnlyDictionary<string, Feriado> feriadosMap,
        IReadOnlyDictionary<string, HorarioFuncionamento> horariosMap)
    {
        var dateStr = data.ToString("yyyy-MM-dd");
        if (feriadosMap.TryGetValue(dateStr, out var feriadoDoDia))
        {
            return feriadoDoDia.AbreEstabelecimento;
        }

        var categoria = data.DayOfWeek switch
        {
            DayOfWeek.Sunday => "Domingo",
            DayOfWeek.Saturday => "Sabado",
            _ => "DiasUteis"
        };

        return !horariosMap.TryGetValue(categoria, out var horario) || horario.Abre;
    }

    /// <summary>
    /// Datas (yyyy-MM-dd) do mês em que o estabelecimento está fechado, para a UI poder
    /// deixar de tratar o teto de folgas simultâneas como violado nesses dias.
    /// </summary>
    public static List<string> GetDiasFechados(int ano, int mes, IEnumerable<Feriado> feriados, IEnumerable<HorarioFuncionamento> horarios)
    {
        var feriadosMap = feriados.ToDictionary(f => f.Data, f => f);
        var horariosMap = BuildHorariosMap(horarios);

        int diasNoMes = DateTime.DaysInMonth(ano, mes);
        var fechados = new List<string>();
        for (int d = 1; d <= diasNoMes; d++)
        {
            var data = new DateTime(ano, mes, d);
            if (!EhDiaAberto(data, feriadosMap, horariosMap))
            {
                fechados.Add(data.ToString("yyyy-MM-dd"));
            }
        }

        return fechados;
    }
}
