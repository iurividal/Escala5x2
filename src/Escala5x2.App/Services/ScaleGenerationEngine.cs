namespace Escala5x2.App.Services;

using Escala5x2.App.Models;

public class ScaleGenerationEngine : IScaleGenerationEngine
{
    public ScaleGenerationResult GenerateMonthScale(ScaleGenerationRequest request)
    {
        if (request.Ano < 1900 || request.Ano > 2100)
        {
            return new ScaleGenerationResult
            {
                Success = false,
                Mensagem = "Ano inválido para geração de escala."
            };
        }

        if (request.Mes < 1 || request.Mes > 12)
        {
            return new ScaleGenerationResult
            {
                Success = false,
                Mensagem = "Mês inválido para geração de escala."
            };
        }

        int daysInMonth = DateTime.DaysInMonth(request.Ano, request.Mes);
        var allDates = Enumerable.Range(1, daysInMonth)
            .Select(d => new DateTime(request.Ano, request.Mes, d))
            .ToList();

        var feriadosMap = request.Feriados.ToDictionary(f => f.Data, f => f);
        var turnosMap = request.Turnos.ToDictionary(t => t.Id, t => t);
        // GroupBy em vez de ToDictionary: não há garantia de unicidade de TipoDia no cadastro,
        // então em caso de duplicidade prevalece o registro mais recente (maior Id).
        var horariosMap = request.Horarios
            .GroupBy(h => h.TipoDia, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(h => h.Id).First(), StringComparer.OrdinalIgnoreCase);

        // Um feriado cadastrado sempre tem precedência sobre o padrão semanal (permite tanto
        // fechar um dia normalmente aberto quanto abrir excepcionalmente um dia normalmente fechado).
        // Na ausência de feriado, o padrão semanal de Horário de Funcionamento decide.
        bool EhDiaAberto(DateTime dt, string dateStr)
        {
            if (feriadosMap.TryGetValue(dateStr, out var feriadoDoDia))
            {
                return feriadoDoDia.AbreEstabelecimento;
            }

            var categoria = dt.DayOfWeek switch
            {
                DayOfWeek.Sunday => "Domingo",
                DayOfWeek.Saturday => "Sabado",
                _ => "DiasUteis"
            };

            return !horariosMap.TryGetValue(categoria, out var horario) || horario.Abre;
        }

        // Identifica setores a processar
        var setoresDict = request.Setores.ToDictionary(s => s.Id, s => s);
        var activeColabs = request.Colaboradores.Where(c => c.Ativo).ToList();

        var setorIds = activeColabs.Select(c => c.SetorId)
            .Concat(request.Setores.Select(s => s.Id))
            .Distinct()
            .ToList();

        var setoresParaProcessar = new List<Setor>();
        foreach (var id in setorIds)
        {
            if (setoresDict.TryGetValue(id, out var s))
            {
                setoresParaProcessar.Add(s);
            }
            else
            {
                var fallbackSetor = new Setor
                {
                    Id = id,
                    Nome = $"Setor {id}",
                    MaxFolgasSimultaneas = 1
                };
                setoresParaProcessar.Add(fallbackSetor);
            }
        }

        // Mapear semanas de segunda a domingo
        var weeks = PartitionMonthIntoWeeks(allDates);

        // Rastreamento de folgas
        var folgasColab = activeColabs.ToDictionary(c => c.Id, _ => new HashSet<DateTime>());
        var folgasPorDiaPorSetor = setoresParaProcessar.ToDictionary(
            s => s.Id,
            _ => allDates.ToDictionary(d => d, _ => 0)
        );

        // Agrupar colaboradores por setor
        foreach (var setor in setoresParaProcessar)
        {
            var colabsSetor = activeColabs.Where(c => c.SetorId == setor.Id).ToList();
            if (!colabsSetor.Any()) continue;

            var folgasPorDia = folgasPorDiaPorSetor[setor.Id];

            // Passo A: Dias fechados (feriado fechado ou fora do horário de funcionamento semanal) — todos folgam
            foreach (var dt in allDates)
            {
                var dateStr = dt.ToString("yyyy-MM-dd");
                if (!EhDiaAberto(dt, dateStr))
                {
                    foreach (var c in colabsSetor)
                    {
                        if (folgasColab[c.Id].Add(dt))
                        {
                            folgasPorDia[dt]++;
                        }
                    }
                }
            }

            // Passo B: Histórico de continuidade entre meses (Restrição rígida CLT max 6 dias)
            foreach (var c in colabsSetor)
            {
                int prevWork = GetPreviousConsecutiveWorkDays(c.Id, request);
                if (prevWork >= 6)
                {
                    // Obrigatório folga no Dia 1
                    var day1 = allDates[0];
                    if (folgasColab[c.Id].Add(day1))
                    {
                        folgasPorDia[day1]++;
                    }
                }
                else if (prevWork == 5)
                {
                    // Obrigatório folga no Dia 1 ou Dia 2
                    var day1 = allDates[0];
                    var day2 = allDates.Count > 1 ? allDates[1] : day1;
                    if (!folgasColab[c.Id].Contains(day1) && !folgasColab[c.Id].Contains(day2))
                    {
                        var chosen = (folgasPorDia[day1] <= folgasPorDia[day2]) ? day1 : day2;
                        if (folgasColab[c.Id].Add(chosen))
                        {
                            folgasPorDia[chosen]++;
                        }
                    }
                }
                else if (prevWork == 4)
                {
                    // Programa folga antes do 3º dia (Dia 1 ou Dia 2)
                    var day1 = allDates[0];
                    var day2 = allDates.Count > 1 ? allDates[1] : day1;
                    if (!folgasColab[c.Id].Contains(day1) && !folgasColab[c.Id].Contains(day2))
                    {
                        var chosen = (folgasPorDia[day2] <= folgasPorDia[day1]) ? day2 : day1;
                        if (folgasColab[c.Id].Add(chosen))
                        {
                            folgasPorDia[chosen]++;
                        }
                    }
                }
            }

            // Passo B2: Atribuir previamente domingos fixos para colaboradores com folga fixa no domingo (0)
            var sundays = allDates.Where(d => d.DayOfWeek == DayOfWeek.Sunday).ToList();
            foreach (var c in colabsSetor)
            {
                if (c.DiaFolgaFixo1 == 0 || c.DiaFolgaFixo2 == 0)
                {
                    foreach (var sun in sundays)
                    {
                        if (folgasColab[c.Id].Add(sun))
                        {
                            folgasPorDia[sun]++;
                        }
                    }
                }
            }

            // Passo C: Rotação equitativa de Domingos (Pelo menos 1 domingo de folga no mês para quem não tem domingo fixo)
            var colabsSemDomingoFixo = colabsSetor.Where(c => c.DiaFolgaFixo1 != 0 && c.DiaFolgaFixo2 != 0).ToList();
            if (sundays.Any() && colabsSemDomingoFixo.Any())
            {
                int k = sundays.Count;
                int m = colabsSemDomingoFixo.Count;

                for (int i = 0; i < m; i++)
                {
                    var sunday = sundays[i % k];
                    if (folgasColab[colabsSemDomingoFixo[i].Id].Add(sunday))
                    {
                        folgasPorDia[sunday]++;
                    }
                }

                // Distribuir domingos excedentes se houver mais domingos que colaboradores
                if (k > m)
                {
                    for (int j = m; j < k; j++)
                    {
                        var extraSunday = sundays[j];
                        var colabToAssign = colabsSemDomingoFixo[j % m];
                        if (folgasColab[colabToAssign.Id].Add(extraSunday))
                        {
                            folgasPorDia[extraSunday]++;
                        }
                    }
                }
            }

            // Dias da semana para evitar folga (dias de pico de movimento)
            var diasEvitarSetor = new HashSet<DayOfWeek>();
            if (!string.IsNullOrWhiteSpace(setor.DiasEvitarFolga))
            {
                foreach (var part in setor.DiasEvitarFolga.Split(',', StringSplitOptions.RemoveEmptyEntries))
                {
                    if (int.TryParse(part.Trim(), out int dowVal) && Enum.IsDefined(typeof(DayOfWeek), dowVal))
                    {
                        diasEvitarSetor.Add((DayOfWeek)dowVal);
                    }
                }
            }

            // Passo D: Alocação gulosa das folgas semanais (Proporção 5x2, 2 folgas por semana cheia)
            foreach (var week in weeks)
            {
                // Ordenar colaboradores para equilibrar a ocupação diária
                var orderedColabs = colabsSetor
                    .OrderBy(c => week.Dates.Count(d => folgasColab[c.Id].Contains(d)))
                    .ToList();

                foreach (var c in orderedColabs)
                {
                    int currentFolgas = week.Dates.Count(d => folgasColab[c.Id].Contains(d));
                    int targetFolgas;

                    if (week.IsFullWeek)
                    {
                        targetFolgas = 2;
                    }
                    else
                    {
                        int len = week.Dates.Count;
                        if (len <= 2)
                        {
                            targetFolgas = currentFolgas; // mantém as já atribuídas por histórico/domingo
                        }
                        else if (len <= 5)
                        {
                            targetFolgas = Math.Max(currentFolgas, 1);
                        }
                        else
                        {
                            targetFolgas = Math.Max(currentFolgas, 2);
                        }
                    }

                    int needed = Math.Max(0, targetFolgas - currentFolgas);
                    if (needed == 0) continue;

                    var availableDates = week.Dates
                        .Where(d => !folgasColab[c.Id].Contains(d))
                        .ToList();

                    // Prioridade 1: Atribuir folga fixa semanal cadastrada no colaborador
                    if (c.DiaFolgaFixo1.HasValue && needed > 0)
                    {
                        var dowFixo1 = (DayOfWeek)c.DiaFolgaFixo1.Value;
                        var dataFixa1 = availableDates.FirstOrDefault(d => d.DayOfWeek == dowFixo1);
                        if (dataFixa1 != default && folgasColab[c.Id].Add(dataFixa1))
                        {
                            folgasPorDia[dataFixa1]++;
                            availableDates.Remove(dataFixa1);
                            needed--;
                        }
                    }

                    if (c.DiaFolgaFixo2.HasValue && needed > 0)
                    {
                        var dowFixo2 = (DayOfWeek)c.DiaFolgaFixo2.Value;
                        var dataFixa2 = availableDates.FirstOrDefault(d => d.DayOfWeek == dowFixo2);
                        if (dataFixa2 != default && folgasColab[c.Id].Add(dataFixa2))
                        {
                            folgasPorDia[dataFixa2]++;
                            availableDates.Remove(dataFixa2);
                            needed--;
                        }
                    }

                    if (needed == 0) continue;

                    int incomingStreak = GetConsecutiveWorkDaysBefore(week.Dates[0], c.Id, folgasColab[c.Id], request);
                    var weekEndDate = week.Dates[^1];
                    bool hasSundayFolga = week.Dates.Any(d => d.DayOfWeek == DayOfWeek.Sunday && folgasColab[c.Id].Contains(d));

                    if (needed == 1)
                    {
                        var bestDay = SelectBestSingleDay(
                            availableDates,
                            folgasPorDia,
                            setor.MaxFolgasSimultaneas,
                            incomingStreak,
                            week.Dates[0],
                            weekEndDate,
                            hasSundayFolga,
                            diasEvitarSetor);

                        if (bestDay.HasValue)
                        {
                            if (folgasColab[c.Id].Add(bestDay.Value))
                            {
                                folgasPorDia[bestDay.Value]++;
                            }
                        }
                    }
                    else if (needed == 2)
                    {
                        var bestPair = SelectBestPairOfDays(
                            availableDates,
                            folgasPorDia,
                            setor.MaxFolgasSimultaneas,
                            incomingStreak,
                            week.Dates[0],
                            weekEndDate,
                            diasEvitarSetor);

                        if (bestPair.HasValue)
                        {
                            if (folgasColab[c.Id].Add(bestPair.Value.Day1))
                            {
                                folgasPorDia[bestPair.Value.Day1]++;
                            }
                            if (folgasColab[c.Id].Add(bestPair.Value.Day2))
                            {
                                folgasPorDia[bestPair.Value.Day2]++;
                            }
                        }
                        else
                        {
                            for (int i = 0; i < needed && i < availableDates.Count; i++)
                            {
                                var remaining = availableDates.Where(d => !folgasColab[c.Id].Contains(d)).ToList();
                                var single = SelectBestSingleDay(
                                    remaining,
                                    folgasPorDia,
                                    setor.MaxFolgasSimultaneas,
                                    incomingStreak,
                                    week.Dates[0],
                                    weekEndDate,
                                    hasSundayFolga);

                                if (single.HasValue)
                                {
                                    if (folgasColab[c.Id].Add(single.Value))
                                    {
                                        folgasPorDia[single.Value]++;
                                    }
                                }
                            }
                        }
                    }
                }
            }

            // Passo E: Verificação e Garantia Final da Regra CLT (Max 6 dias consecutivos)
            foreach (var c in colabsSetor)
            {
                EnforceCltMax6Days(c.Id, allDates, folgasColab[c.Id], folgasPorDia, setor.MaxFolgasSimultaneas, request);
            }

            // Passo F: Garantia Estrita da Regra 5x2 (Se folgou no Domingo, pega somente mais 1 na semana)
            foreach (var week in weeks)
            {
                if (!week.IsFullWeek) continue;

                foreach (var c in colabsSetor)
                {
                    var folgasNaSemana = week.Dates.Where(d => folgasColab[c.Id].Contains(d)).ToList();
                    bool temDomingoNestaSemana = folgasNaSemana.Any(d => d.DayOfWeek == DayOfWeek.Sunday);

                    int maxFolgasUteisPermitidas = temDomingoNestaSemana ? 1 : 2;

                    var folgasUteis = folgasNaSemana.Where(d => d.DayOfWeek != DayOfWeek.Sunday).ToList();
                    while (folgasUteis.Count > maxFolgasUteisPermitidas)
                    {
                        var remover = folgasUteis.Last();
                        folgasColab[c.Id].Remove(remover);
                        folgasPorDia[remover]--;
                        folgasUteis.Remove(remover);
                        folgasNaSemana.Remove(remover);
                    }
                }
            }
        }

        // Geração dos Alertas de Desfalque
        var alertas = new List<AlertaDesfalque>();
        foreach (var dt in allDates)
        {
            var dateStr = dt.ToString("yyyy-MM-dd");
            if (!EhDiaAberto(dt, dateStr))
            {
                // Empresa fechada: não gera alerta de freelancer nem cobra teto de folgas simultâneas
                continue;
            }

            foreach (var setor in setoresParaProcessar)
            {
                var colabsSetor = activeColabs.Where(c => c.SetorId == setor.Id).ToList();
                if (!colabsSetor.Any()) continue;

                int folgasCount = colabsSetor.Count(c => folgasColab[c.Id].Contains(dt));
                if (folgasCount > setor.MaxFolgasSimultaneas)
                {
                    int deficit = folgasCount - setor.MaxFolgasSimultaneas;
                    alertas.Add(new AlertaDesfalque
                    {
                        SetorId = setor.Id,
                        SetorNome = setor.Nome,
                        Data = dateStr,
                        FolgasCount = folgasCount,
                        MaxPermitido = setor.MaxFolgasSimultaneas,
                        FreelancersNecessarios = deficit,
                        Mensagem = $"Setor '{setor.Nome}' possui {folgasCount} folgas em {dateStr}, excedendo o limite de {setor.MaxFolgasSimultaneas}. Necessário {deficit} freelancer(s)."
                    });
                }
            }
        }

        // Geração da grade de EscalaDia
        var dias = new List<EscalaDia>();
        foreach (var dt in allDates)
        {
            var dateStr = dt.ToString("yyyy-MM-dd");
            bool isHoliday = feriadosMap.TryGetValue(dateStr, out var feriado);

            foreach (var colab in activeColabs)
            {
                bool isFolga = folgasColab.TryGetValue(colab.Id, out var colabFolgas) && colabFolgas.Contains(dt);

                var escalaDia = new EscalaDia
                {
                    EscalaMesId = request.EscalaMesId ?? 0,
                    ColaboradorId = colab.Id,
                    ColaboradorNome = colab.Nome,
                    Data = dateStr
                };

                if (isFolga)
                {
                    escalaDia.Tipo = "Folga";
                    escalaDia.TurnoId = null;
                    escalaDia.TurnoNome = null;
                }
                else if (isHoliday && feriado!.AbreEstabelecimento)
                {
                    escalaDia.Tipo = "FeriadoTrabalhado";
                    escalaDia.TurnoId = colab.TurnoPadraoId;
                    escalaDia.TurnoNome = ObterNomeTurnoComSabado(colab, dt, turnosMap);
                }
                else
                {
                    escalaDia.Tipo = "Trabalho";
                    escalaDia.TurnoId = colab.TurnoPadraoId;
                    escalaDia.TurnoNome = ObterNomeTurnoComSabado(colab, dt, turnosMap);
                }

                if (!escalaDia.TurnoId.HasValue && request.Turnos.Any() && escalaDia.Tipo != "Folga")
                {
                    escalaDia.TurnoId = request.Turnos[0].Id;
                    escalaDia.TurnoNome = request.Turnos[0].Nome;
                }

                dias.Add(escalaDia);
            }
        }

        return new ScaleGenerationResult
        {
            Success = true,
            Dias = dias,
            Alertas = alertas
        };
    }

    private static string? ObterNomeTurnoComSabado(Colaborador colab, DateTime date, Dictionary<int, Turno> turnosMap)
    {
        if (colab.TurnoPadraoId.HasValue && turnosMap.TryGetValue(colab.TurnoPadraoId.Value, out var t))
        {
            if (date.DayOfWeek == DayOfWeek.Saturday && t.PossuiHorarioSabado && !string.IsNullOrWhiteSpace(t.EntradaSabado) && !string.IsNullOrWhiteSpace(t.SaidaSabado))
            {
                return $"{t.Nome} (Sáb: {t.EntradaSabado}-{t.SaidaSabado})";
            }
            return t.Nome;
        }
        return colab.TurnoPadraoNome;
    }

    private static List<CalendarWeek> PartitionMonthIntoWeeks(List<DateTime> allDates)
    {
        var weeks = new List<CalendarWeek>();
        var currentWeekDates = new List<DateTime>();

        for (int i = 0; i < allDates.Count; i++)
        {
            var dt = allDates[i];
            currentWeekDates.Add(dt);

            // A semana começa no domingo e termina no sábado (ou no último dia do mês)
            if (dt.DayOfWeek == DayOfWeek.Saturday || i == allDates.Count - 1)
            {
                weeks.Add(new CalendarWeek(currentWeekDates));
                currentWeekDates = new List<DateTime>();
            }
        }

        return weeks;
    }

    private static int GetPreviousConsecutiveWorkDays(int colabId, ScaleGenerationRequest request)
    {
        var colabHistory = request.HistoricoDiasAnteriores
            .Where(h => h.ColaboradorId == colabId)
            .ToList();

        if (!colabHistory.Any()) return 0;

        var day1 = new DateTime(request.Ano, request.Mes, 1);
        var dateMap = colabHistory.ToDictionary(h => h.Data, h => h.Tipo);

        int count = 0;
        for (int i = 1; i <= 6; i++)
        {
            var prevDateStr = day1.AddDays(-i).ToString("yyyy-MM-dd");
            if (dateMap.TryGetValue(prevDateStr, out var tipo))
            {
                if (tipo == "Trabalho" || tipo == "FeriadoTrabalhado")
                {
                    count++;
                }
                else
                {
                    break;
                }
            }
            else
            {
                break;
            }
        }

        // Fallback sequencial se as datas não coincidirem
        if (count == 0 && colabHistory.Any())
        {
            for (int i = colabHistory.Count - 1; i >= 0; i--)
            {
                if (colabHistory[i].Tipo == "Trabalho" || colabHistory[i].Tipo == "FeriadoTrabalhado")
                {
                    count++;
                    if (count == 6) break;
                }
                else
                {
                    break;
                }
            }
        }

        return count;
    }

    private static int GetConsecutiveWorkDaysBefore(
        DateTime startDate,
        int colabId,
        HashSet<DateTime> folgas,
        ScaleGenerationRequest request)
    {
        int streak = 0;
        var checkDate = startDate.AddDays(-1);

        while (true)
        {
            if (checkDate.Year == request.Ano && checkDate.Month == request.Mes)
            {
                if (folgas.Contains(checkDate))
                {
                    break;
                }
                streak++;
                checkDate = checkDate.AddDays(-1);
            }
            else
            {
                var colabHistory = request.HistoricoDiasAnteriores
                    .Where(h => h.ColaboradorId == colabId)
                    .ToList();
                if (colabHistory.Any())
                {
                    var dateMap = colabHistory.ToDictionary(h => h.Data, h => h.Tipo);
                    while (true)
                    {
                        var prevDateStr = checkDate.ToString("yyyy-MM-dd");
                        if (dateMap.TryGetValue(prevDateStr, out var tipo))
                        {
                            if (tipo == "Trabalho" || tipo == "FeriadoTrabalhado")
                            {
                                streak++;
                                checkDate = checkDate.AddDays(-1);
                            }
                            else
                            {
                                break;
                            }
                        }
                        else
                        {
                            break;
                        }
                    }
                }
                break;
            }
        }

        return streak;
    }

    private static DateTime? SelectBestSingleDay(
        List<DateTime> availableDates,
        Dictionary<DateTime, int> folgasPorDia,
        int maxFolgasSimultaneas,
        int incomingStreak,
        DateTime weekStartDate,
        DateTime weekEndDate,
        bool hasSundayFolga,
        HashSet<DayOfWeek>? diasEvitarSetor = null)
    {
        if (!availableDates.Any()) return null;

        DateTime? bestDay = null;
        int bestScore = int.MaxValue;

        foreach (var d in availableDates)
        {
            int score = 0;

            int daysFromStart = (d - weekStartDate).Days;
            int streakBefore = incomingStreak + daysFromStart;
            if (streakBefore > 6)
            {
                score += 1_000_000;
            }

            if (hasSundayFolga)
            {
                int streakAfter = (weekEndDate - d).Days - 1;
                if (streakAfter > 6)
                {
                    score += 1_000_000;
                }
            }

            int currentOnDay = folgasPorDia.TryGetValue(d, out var count) ? count : 0;
            if (currentOnDay >= maxFolgasSimultaneas)
            {
                score += 10000 * (currentOnDay - maxFolgasSimultaneas + 1);
            }
            else
            {
                score += currentOnDay * 100;
            }

            // Penalidade alta para dias de pico do setor (evitar folgas)
            if (diasEvitarSetor != null && diasEvitarSetor.Contains(d.DayOfWeek))
            {
                score += 50_000;
            }

            // Preferência por dias centrais para melhor equilíbrio com domingo
            score += d.DayOfWeek switch
            {
                DayOfWeek.Wednesday => 0,
                DayOfWeek.Thursday => 2,
                DayOfWeek.Tuesday => 4,
                DayOfWeek.Friday => 6,
                DayOfWeek.Monday => 10,
                DayOfWeek.Saturday => 12,
                _ => 20
            };

            if (score < bestScore)
            {
                bestScore = score;
                bestDay = d;
            }
        }

        return bestDay;
    }

    private static (DateTime Day1, DateTime Day2)? SelectBestPairOfDays(
        List<DateTime> availableDates,
        Dictionary<DateTime, int> folgasPorDia,
        int maxFolgasSimultaneas,
        int incomingStreak,
        DateTime weekStartDate,
        DateTime weekEndDate,
        HashSet<DayOfWeek>? diasEvitarSetor = null)
    {
        if (availableDates.Count < 2) return null;

        (DateTime Day1, DateTime Day2)? bestPair = null;
        int bestScore = int.MaxValue;

        for (int i = 0; i < availableDates.Count - 1; i++)
        {
            for (int j = i + 1; j < availableDates.Count; j++)
            {
                var d1 = availableDates[i];
                var d2 = availableDates[j];

                int score = 0;

                // Streak antes da primeira folga
                int streakBefore = incomingStreak + (d1 - weekStartDate).Days;
                if (streakBefore > 6)
                {
                    score += 1_000_000;
                }

                // Streak entre as duas folgas
                int streakBetween = (d2 - d1).Days - 1;
                if (streakBetween > 6)
                {
                    score += 1_000_000;
                }

                // Streak após a segunda folga até o fim da semana
                int streakAfter = (weekEndDate - d2).Days;
                if (streakAfter > 4)
                {
                    score += 20 * (streakAfter - 4);
                }

                int count1 = folgasPorDia.TryGetValue(d1, out var c1) ? c1 : 0;
                int count2 = folgasPorDia.TryGetValue(d2, out var c2) ? c2 : 0;

                if (count1 >= maxFolgasSimultaneas)
                {
                    score += 10000 * (count1 - maxFolgasSimultaneas + 1);
                }
                else
                {
                    score += count1 * 100;
                }

                if (count2 >= maxFolgasSimultaneas)
                {
                    score += 10000 * (count2 - maxFolgasSimultaneas + 1);
                }
                else
                {
                    score += count2 * 100;
                }

                // Penalidade para dias de pico
                if (diasEvitarSetor != null)
                {
                    if (diasEvitarSetor.Contains(d1.DayOfWeek)) score += 50_000;
                    if (diasEvitarSetor.Contains(d2.DayOfWeek)) score += 50_000;
                }

                int spacing = (d2 - d1).Days;
                if (spacing == 1)
                {
                    score += 30; // Pequena preferência por folgas espaçadas
                }
                else if (spacing >= 2 && spacing <= 4)
                {
                    score += 0; // Ideal (ex: terça e sexta)
                }
                else
                {
                    score += 10;
                }

                if (score < bestScore)
                {
                    bestScore = score;
                    bestPair = (d1, d2);
                }
            }
        }

        return bestPair;
    }

    private static void EnforceCltMax6Days(
        int colabId,
        List<DateTime> allDates,
        HashSet<DateTime> folgas,
        Dictionary<DateTime, int> folgasPorDia,
        int maxFolgasSimultaneas,
        ScaleGenerationRequest request)
    {
        int prevWork = GetPreviousConsecutiveWorkDays(colabId, request);
        int currentStreak = prevWork;

        for (int i = 0; i < allDates.Count; i++)
        {
            var dt = allDates[i];
            if (folgas.Contains(dt))
            {
                currentStreak = 0;
            }
            else
            {
                currentStreak++;
                if (currentStreak > 6)
                {
                    // Inserir folga obrigatória para não ultrapassar 6 dias
                    folgas.Add(dt);
                    folgasPorDia[dt]++;
                    currentStreak = 0;
                }
            }
        }
    }

    private class CalendarWeek
    {
        public List<DateTime> Dates { get; }
        public bool IsFullWeek => Dates.Count == 7 &&
                                  Dates[0].DayOfWeek == DayOfWeek.Sunday &&
                                  Dates[^1].DayOfWeek == DayOfWeek.Saturday;

        public CalendarWeek(List<DateTime> dates)
        {
            Dates = dates;
        }
    }
}
