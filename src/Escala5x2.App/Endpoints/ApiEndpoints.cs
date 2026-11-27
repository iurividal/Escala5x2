using System.Globalization;
using System.Text;
using Escala5x2.App.Data;
using Escala5x2.App.Models;
using Escala5x2.App.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Escala5x2.App.Endpoints;

public static class ApiEndpoints
{
    public static void MapApiEndpoints(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api");

        // -------------------------------------------------------------
        // Empresa Endpoints
        // -------------------------------------------------------------
        api.MapGet("/empresa", async (IEmpresaRepository repo) =>
        {
            var empresa = await repo.GetAsync();
            return Results.Ok(empresa ?? new Empresa());
        });

        api.MapPost("/empresa", async (Empresa empresa, IEmpresaRepository repo) =>
        {
            await repo.SaveAsync(empresa);
            return Results.Ok(empresa);
        });

        // -------------------------------------------------------------
        // Horários de Funcionamento Endpoints
        // -------------------------------------------------------------
        api.MapGet("/horarios", async (IHorarioFuncionamentoRepository repo) =>
        {
            var horarios = await repo.GetAllAsync();
            return Results.Ok(horarios);
        });

        api.MapPost("/horarios", async (HorarioFuncionamento horario, IHorarioFuncionamentoRepository repo) =>
        {
            if (horario.Id > 0)
            {
                await repo.UpdateAsync(horario);
            }
            else
            {
                await repo.AddAsync(horario);
            }
            return Results.Ok(horario);
        });

        // -------------------------------------------------------------
        // Setores Endpoints
        // -------------------------------------------------------------
        api.MapGet("/setores", async (ISetorRepository repo) =>
        {
            var setores = await repo.GetAllAsync();
            return Results.Ok(setores);
        });

        api.MapPost("/setores", async (Setor setor, ISetorRepository repo) =>
        {
            if (setor.Id > 0)
            {
                await repo.UpdateAsync(setor);
            }
            else
            {
                await repo.AddAsync(setor);
            }
            return Results.Ok(setor);
        });

        api.MapDelete("/setores/{id:int}", async (int id, ISetorRepository repo, IColaboradorRepository colabRepo) =>
        {
            var colabs = await colabRepo.GetAllAsync(false);
            var vinculados = colabs.Where(c => c.SetorId == id).ToList();
            if (vinculados.Any())
            {
                var nomes = string.Join(", ", vinculados.Take(3).Select(c => c.Nome));
                var msg = vinculados.Count > 3 ? $"{nomes} e outros" : nomes;
                return Results.BadRequest(new { 
                    message = $"Não é possível excluir o setor pois existem {vinculados.Count} colaborador(es) vinculado(s) a ele ({msg}). Altere o setor dos colaboradores antes de excluir." 
                });
            }

            try
            {
                var deleted = await repo.DeleteAsync(id);
                return Results.Ok(new { success = deleted });
            }
            catch (Exception)
            {
                return Results.BadRequest(new { message = "Não é possível excluir este setor pois ele possui registros vinculados." });
            }
        });

        // -------------------------------------------------------------
        // Turnos Endpoints
        // -------------------------------------------------------------
        api.MapGet("/turnos", async (ITurnoRepository repo) =>
        {
            var turnos = await repo.GetAllAsync();
            return Results.Ok(turnos);
        });

        api.MapPost("/turnos", async (Turno turno, ITurnoRepository repo) =>
        {
            if (turno.CargaHoraria <= 0 || (turno.PossuiHorarioSabado && (!turno.CargaHorariaSabado.HasValue || turno.CargaHorariaSabado.Value <= 0)))
            {
                turno.RecalcularCargaHoraria();
            }

            if (turno.Id > 0)
            {
                await repo.UpdateAsync(turno);
            }
            else
            {
                await repo.AddAsync(turno);
            }
            return Results.Ok(turno);
        });

        api.MapDelete("/turnos/{id:int}", async (int id, ITurnoRepository repo, IColaboradorRepository colabRepo) =>
        {
            var colabs = await colabRepo.GetAllAsync(false);
            var vinculados = colabs.Where(c => c.TurnoPadraoId == id).ToList();
            if (vinculados.Any())
            {
                var nomes = string.Join(", ", vinculados.Take(3).Select(c => c.Nome));
                var msg = vinculados.Count > 3 ? $"{nomes} e outros" : nomes;
                return Results.BadRequest(new { 
                    message = $"Não é possível excluir o turno pois existem {vinculados.Count} colaborador(es) vinculado(s) a ele ({msg}). Altere o turno padrão dos colaboradores antes de excluir." 
                });
            }

            try
            {
                var deleted = await repo.DeleteAsync(id);
                return Results.Ok(new { success = deleted });
            }
            catch (Exception)
            {
                return Results.BadRequest(new { message = "Não é possível excluir este turno pois ele já possui registros ou escalas vinculadas a ele." });
            }
        });

        // -------------------------------------------------------------
        // Colaboradores Endpoints
        // -------------------------------------------------------------
        api.MapGet("/colaboradores", async (bool? apenasAtivos, IColaboradorRepository repo) =>
        {
            var colaboradores = await repo.GetAllAsync(apenasAtivos ?? false);
            return Results.Ok(colaboradores);
        });

        api.MapPost("/colaboradores", async (Colaborador colaborador, IColaboradorRepository repo) =>
        {
            if (colaborador.Id > 0)
            {
                await repo.UpdateAsync(colaborador);
            }
            else
            {
                await repo.AddAsync(colaborador);
            }
            return Results.Ok(colaborador);
        });

        api.MapDelete("/colaboradores/{id:int}", async (int id, IColaboradorRepository repo) =>
        {
            var deleted = await repo.DeleteAsync(id);
            return Results.Ok(new { success = deleted });
        });

        api.MapGet("/colaboradores/modelo-csv", () =>
        {
            var conteudo = ColaboradorCsvImporter.GerarModeloCsv();
            var bytes = new System.Text.UTF8Encoding(true).GetPreamble().Concat(Encoding.UTF8.GetBytes(conteudo)).ToArray();
            return Results.File(bytes, "text/csv", "modelo_importacao_colaboradores.csv");
        });

        api.MapPost("/colaboradores/importar-csv", async (ImportarCsvRequest request, IColaboradorRepository colabRepo, ISetorRepository setorRepo, ITurnoRepository turnoRepo) =>
        {
            var setores = (await setorRepo.GetAllAsync()).ToDictionary(s => s.Nome.Trim(), s => s, StringComparer.OrdinalIgnoreCase);
            var turnos = (await turnoRepo.GetAllAsync()).ToDictionary(t => t.Nome.Trim(), t => t, StringComparer.OrdinalIgnoreCase);

            var resultado = ColaboradorCsvImporter.Parse(request.CsvContent ?? string.Empty, setores, turnos);

            foreach (var colaborador in resultado.Validos)
            {
                await colabRepo.AddAsync(colaborador);
            }

            return Results.Ok(new
            {
                totalLinhas = resultado.TotalLinhas,
                importados = resultado.Validos.Count,
                erros = resultado.Erros.Select(e => new { linha = e.Linha, mensagem = e.Mensagem })
            });
        });

        // -------------------------------------------------------------
        // Freelancers Endpoints
        // -------------------------------------------------------------
        api.MapGet("/freelancers", async (IFreelancerRepository repo) =>
        {
            var freelancers = await repo.GetAllAsync();
            return Results.Ok(freelancers);
        });

        api.MapPost("/freelancers", async (Freelancer freelancer, IFreelancerRepository repo) =>
        {
            if (freelancer.Id > 0)
            {
                await repo.UpdateAsync(freelancer);
            }
            else
            {
                await repo.AddAsync(freelancer);
            }
            return Results.Ok(freelancer);
        });

        api.MapDelete("/freelancers/{id:int}", async (int id, IFreelancerRepository repo) =>
        {
            var deleted = await repo.DeleteAsync(id);
            return Results.Ok(new { success = deleted });
        });

        // -------------------------------------------------------------
        // Feriados Endpoints
        // -------------------------------------------------------------
        api.MapGet("/feriados", async (int? ano, int? mes, IFeriadoRepository repo) =>
        {
            var feriados = (ano.HasValue && mes.HasValue)
                ? await repo.GetByAnoMesAsync(ano.Value, mes.Value)
                : await repo.GetAllAsync();
            return Results.Ok(feriados);
        });

        api.MapPost("/feriados", async (Feriado feriado, IFeriadoRepository repo) =>
        {
            if (feriado.Id > 0)
            {
                await repo.UpdateAsync(feriado);
            }
            else
            {
                await repo.AddAsync(feriado);
            }
            return Results.Ok(feriado);
        });

        api.MapDelete("/feriados/{id:int}", async (int id, IFeriadoRepository repo) =>
        {
            var deleted = await repo.DeleteAsync(id);
            return Results.Ok(new { success = deleted });
        });

        // -------------------------------------------------------------
        // Escala Endpoints
        // -------------------------------------------------------------

        // POST /api/escala/gerar
        api.MapPost("/escala/gerar", async (
            GerarEscalaRequest request,
            IScaleGenerationEngine engine,
            IEscalaRepository escalaRepo,
            IColaboradorRepository colabRepo,
            ISetorRepository setorRepo,
            ITurnoRepository turnoRepo,
            IFeriadoRepository feriadoRepo,
            IHorarioFuncionamentoRepository horarioRepo) =>
        {
            if (request.Ano < 1900 || request.Ano > 2100 || request.Mes < 1 || request.Mes > 12)
            {
                return Results.BadRequest(new { success = false, mensagem = "Ano ou mês inválido." });
            }

            var colabs = (await colabRepo.GetAllAsync(apenasAtivos: true)).ToList();
            var setores = (await setorRepo.GetAllAsync()).ToList();
            var turnos = (await turnoRepo.GetAllAsync()).ToList();
            var feriados = (await feriadoRepo.GetAllAsync()).ToList();
            var horarios = (await horarioRepo.GetAllAsync()).ToList();

            // Obter ou criar EscalaMes
            var escalaMes = await escalaRepo.GetEscalaMesAsync(request.Ano, request.Mes);
            if (escalaMes != null)
            {
                await escalaRepo.DeleteDiasByEscalaMesIdAsync(escalaMes.Id);
            }
            else
            {
                escalaMes = new EscalaMes
                {
                    Ano = request.Ano,
                    Mes = request.Mes,
                    DataCriacao = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                    Status = "Gerada"
                };
                int newId = await escalaRepo.CreateEscalaMesAsync(escalaMes);
                escalaMes.Id = newId;
            }

            // Histórico do mês anterior
            var historico = new List<HistoricoDiaAnterior>();
            int prevAno = request.Mes == 1 ? request.Ano - 1 : request.Ano;
            int prevMes = request.Mes == 1 ? 12 : request.Mes - 1;
            var prevEscala = await escalaRepo.GetEscalaMesAsync(prevAno, prevMes);
            if (prevEscala != null)
            {
                var prevDias = await escalaRepo.GetDiasByEscalaMesIdAsync(prevEscala.Id);
                historico = prevDias.Select(d => new HistoricoDiaAnterior(d.ColaboradorId, d.Data, d.Tipo)).ToList();
            }

            var engineRequest = new ScaleGenerationRequest
            {
                Ano = request.Ano,
                Mes = request.Mes,
                EscalaMesId = escalaMes.Id,
                Colaboradores = colabs,
                Setores = setores,
                Turnos = turnos,
                Feriados = feriados,
                Horarios = horarios,
                HistoricoDiasAnteriores = historico
            };

            var engineResult = engine.GenerateMonthScale(engineRequest);
            if (!engineResult.Success)
            {
                return Results.BadRequest(new { success = false, mensagem = engineResult.Mensagem });
            }

            // Persistir dias gerados
            await escalaRepo.AddDiasAsync(engineResult.Dias);

            // Re-ler dias do banco para garantir integridade e ids gerados
            var diasSalvos = (await escalaRepo.GetDiasByEscalaMesIdAsync(escalaMes.Id)).ToList();

            var colabsMap = colabs.ToDictionary(c => c.Id, c => c);
            var turnosMap = turnos.ToDictionary(t => t.Id, t => t);
            var setoresMap = setores.ToDictionary(s => s.Id, s => s);

            var diasDto = diasSalvos.Select(d => ToEscalaDiaDto(d, colabsMap, turnosMap, setoresMap)).ToList();
            var setoresGrouped = GroupBySetor(diasDto, setoresMap, colabsMap);
            var diasFechados = CalendarioFuncionamento.GetDiasFechados(request.Ano, request.Mes, feriados, horarios);

            return Results.Ok(new
            {
                success = true,
                mensagem = "Escala gerada com sucesso.",
                escalaMes,
                dias = diasDto,
                setores = setoresGrouped,
                alertas = engineResult.Alertas,
                diasFechados
            });
        });

        // GET /api/escala/{ano}/{mes}
        api.MapGet("/escala/{ano:int}/{mes:int}", async (
            int ano,
            int mes,
            IEscalaRepository escalaRepo,
            IColaboradorRepository colabRepo,
            ISetorRepository setorRepo,
            ITurnoRepository turnoRepo,
            IFeriadoRepository feriadoRepo,
            IHorarioFuncionamentoRepository horarioRepo,
            IEscalaFreelancerRepository escalaFreeRepo) =>
        {
            var escalaMes = await escalaRepo.GetEscalaMesAsync(ano, mes);
            if (escalaMes == null)
            {
                return Results.NotFound(new { success = false, mensagem = $"Escala para {ano}/{mes} não encontrada." });
            }

            var dias = (await escalaRepo.GetDiasByEscalaMesIdAsync(escalaMes.Id)).ToList();
            var colabs = (await colabRepo.GetAllAsync()).ToDictionary(c => c.Id, c => c);
            var turnos = (await turnoRepo.GetAllAsync()).ToDictionary(t => t.Id, t => t);
            var setores = (await setorRepo.GetAllAsync()).ToDictionary(s => s.Id, s => s);
            var feriados = (await feriadoRepo.GetByAnoMesAsync(ano, mes)).ToList();
            var horarios = (await horarioRepo.GetAllAsync()).ToList();
            var reforcos = (await escalaFreeRepo.GetByEscalaMesIdAsync(escalaMes.Id)).ToList();

            var diasDto = dias.Select(d => ToEscalaDiaDto(d, colabsMap: colabs, turnosMap: turnos, setoresMap: setores)).ToList();
            var setoresGrouped = GroupBySetor(diasDto, setores, colabs);
            var alertas = CalculateAlertas(diasDto, setores, feriados, horarios);
            var diasFechados = CalendarioFuncionamento.GetDiasFechados(ano, mes, feriados, horarios);

            return Results.Ok(new
            {
                success = true,
                escalaMes,
                dias = diasDto,
                setores = setoresGrouped,
                reforcos,
                alertas,
                diasFechados
            });
        });

        // POST /api/escala/reforco
        api.MapPost("/escala/reforco", async (
            EscalaFreelancer reforco,
            IEscalaFreelancerRepository escalaFreeRepo) =>
        {
            if (reforco.FreelancerId <= 0 || reforco.SetorId <= 0 || string.IsNullOrWhiteSpace(reforco.Data))
            {
                return Results.BadRequest(new { success = false, mensagem = "Dados incompletos para inclusão do reforço." });
            }

            var id = await escalaFreeRepo.AddAsync(reforco);
            var created = await escalaFreeRepo.GetByIdAsync(id);
            return Results.Ok(new { success = true, reforco = created });
        });

        // DELETE /api/escala/reforco/{id}
        api.MapDelete("/escala/reforco/{id:int}", async (
            int id,
            IEscalaFreelancerRepository escalaFreeRepo) =>
        {
            var deleted = await escalaFreeRepo.DeleteAsync(id);
            return deleted
                ? Results.Ok(new { success = true })
                : Results.NotFound(new { success = false, mensagem = "Reforço não encontrado." });
        });

        // POST /api/escala/ajustar-dia
        api.MapPost("/escala/ajustar-dia", async (
            AjustarDiaRequest request,
            IEscalaRepository escalaRepo,
            IColaboradorRepository colabRepo,
            ISetorRepository setorRepo,
            ITurnoRepository turnoRepo) =>
        {
            int targetId = request.EscalaDiaId ?? request.Id ?? 0;
            if (targetId <= 0)
            {
                return Results.BadRequest(new { success = false, mensagem = "ID do dia de escala não informado." });
            }

            var dia = await escalaRepo.GetDiaByIdAsync(targetId);
            if (dia == null)
            {
                return Results.NotFound(new { success = false, mensagem = "Dia da escala não encontrado." });
            }

            string normalizedTipo = NormalizeTipo(request.Tipo);
            dia.Tipo = normalizedTipo;
            dia.IsManualOverride = true;

            if (normalizedTipo == "Afastamento")
            {
                dia.TurnoId = null;
                dia.MotivoAfastamento = request.MotivoAfastamento ?? dia.MotivoAfastamento ?? "Atestado Médico";
                dia.DetalheAfastamento = request.DetalheAfastamento ?? dia.DetalheAfastamento;
                if (!string.IsNullOrEmpty(request.DocumentoNome))
                {
                    if (request.DocumentoNome == "__REMOVE__")
                    {
                        dia.DocumentoNome = null;
                        dia.DocumentoBase64 = null;
                    }
                    else
                    {
                        dia.DocumentoNome = request.DocumentoNome;
                        dia.DocumentoBase64 = request.DocumentoBase64;
                    }
                }
            }
            else if (normalizedTipo == "Trabalho" || normalizedTipo == "FeriadoTrabalhado")
            {
                dia.MotivoAfastamento = null;
                dia.DetalheAfastamento = null;
                dia.DocumentoNome = null;
                dia.DocumentoBase64 = null;

                if (request.TurnoId.HasValue && request.TurnoId.Value > 0)
                {
                    dia.TurnoId = request.TurnoId.Value;
                }
                else if (!dia.TurnoId.HasValue)
                {
                    var colab = await colabRepo.GetByIdAsync(dia.ColaboradorId);
                    dia.TurnoId = colab?.TurnoPadraoId;
                }
            }
            else
            {
                dia.TurnoId = null;
                dia.MotivoAfastamento = null;
                dia.DetalheAfastamento = null;
                dia.DocumentoNome = null;
                dia.DocumentoBase64 = null;
            }

            await escalaRepo.UpdateDiaAsync(dia);

            // Validação de regras após o ajuste
            var allDiasEscala = (await escalaRepo.GetDiasByEscalaMesIdAsync(dia.EscalaMesId)).ToList();
            var colabObj = await colabRepo.GetByIdAsync(dia.ColaboradorId);
            var setorObj = colabObj != null ? await setorRepo.GetByIdAsync(colabObj.SetorId) : null;

            // Validação 1: Limite CLT 6 dias para este colaborador
            var colabDias = allDiasEscala
                .Where(d => d.ColaboradorId == dia.ColaboradorId)
                .OrderBy(d => d.Data)
                .ToList();

            int maxConsecutiveWork = 0;
            int currentStreak = 0;
            foreach (var d in colabDias)
            {
                if (d.Tipo == "Trabalho" || d.Tipo == "FeriadoTrabalhado")
                {
                    currentStreak++;
                    if (currentStreak > maxConsecutiveWork)
                        maxConsecutiveWork = currentStreak;
                }
                else
                {
                    currentStreak = 0;
                }
            }

            bool cltOk = maxConsecutiveWork <= 6;

            // Validação 2: Teto de folgas do setor no dia alterado
            int maxPermitido = setorObj?.MaxFolgasSimultaneas ?? 1;
            int folgasNoDia = 0;
            if (colabObj != null)
            {
                var colabsSetorIds = (await colabRepo.GetBySetorIdAsync(colabObj.SetorId)).Select(c => c.Id).ToHashSet();
                folgasNoDia = allDiasEscala
                    .Where(d => d.Data == dia.Data && colabsSetorIds.Contains(d.ColaboradorId))
                    .Count(d => d.Tipo == "Folga" || d.Tipo == "Domingo");
            }

            bool setorOk = folgasNoDia <= maxPermitido;

            string aviso = "";
            if (!cltOk)
            {
                aviso += $"Aviso CLT: Colaborador excede 6 dias de trabalho consecutivos ({maxConsecutiveWork} dias). ";
            }
            if (!setorOk)
            {
                aviso += $"Aviso Setor: {folgasNoDia} folgas simultâneas no setor, excedendo o teto de {maxPermitido}.";
            }

            var updatedDia = await escalaRepo.GetDiaByIdAsync(dia.Id);

            return Results.Ok(new
            {
                success = true,
                dia = updatedDia,
                validacao = new
                {
                    valido = cltOk && setorOk,
                    cltValido = cltOk,
                    setorValido = setorOk,
                    maxConsecutiveWork,
                    folgasNoDia,
                    maxPermitido,
                    mensagem = string.IsNullOrWhiteSpace(aviso) ? "Ajuste realizado em conformidade com as regras." : aviso.Trim()
                }
            });
        });

        // POST /api/escala/alocar-freelancer
        api.MapPost("/escala/alocar-freelancer", async (
            AlocarFreelancerRequest request,
            IEscalaRepository escalaRepo) =>
        {
            int targetId = request.EscalaDiaId ?? request.Id ?? 0;
            if (targetId <= 0)
            {
                return Results.BadRequest(new { success = false, mensagem = "ID do dia de escala não informado." });
            }

            var dia = await escalaRepo.GetDiaByIdAsync(targetId);
            if (dia == null)
            {
                return Results.NotFound(new { success = false, mensagem = "Dia da escala não encontrado." });
            }

            var updated = await escalaRepo.AlocarFreelancerAsync(targetId, request.FreelancerId);
            return Results.Ok(new
            {
                success = updated,
                escalaDiaId = targetId,
                freelancerId = request.FreelancerId
            });
        });

        // GET /api/escala/documento/{diaId:int}
        api.MapGet("/escala/documento/{diaId:int}", async (int diaId, IEscalaRepository repo) =>
        {
            var dia = await repo.GetDiaByIdAsync(diaId);
            if (dia == null || string.IsNullOrEmpty(dia.DocumentoBase64))
            {
                return Results.NotFound(new { message = "Nenhum documento anexado para este registro de afastamento." });
            }

            string base64Data = dia.DocumentoBase64;
            string contentType = "application/octet-stream";

            if (base64Data.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
            {
                var commaIndex = base64Data.IndexOf(',');
                if (commaIndex > 0)
                {
                    var header = base64Data.Substring(5, commaIndex - 5);
                    var semiIndex = header.IndexOf(';');
                    if (semiIndex > 0)
                    {
                        contentType = header.Substring(0, semiIndex);
                    }
                    base64Data = base64Data.Substring(commaIndex + 1);
                }
            }

            try
            {
                byte[] bytes = Convert.FromBase64String(base64Data);
                string fileName = !string.IsNullOrWhiteSpace(dia.DocumentoNome) ? dia.DocumentoNome : $"afastamento_{diaId}";
                return Results.File(bytes, contentType, fileName);
            }
            catch (Exception)
            {
                return Results.BadRequest(new { message = "Formato do documento anexado é inválido." });
            }
        });
    }

    // -------------------------------------------------------------
    // Helper Methods
    // -------------------------------------------------------------

    private static string NormalizeTipo(string rawTipo)
    {
        if (string.IsNullOrWhiteSpace(rawTipo)) return "Trabalho";
        var t = rawTipo.Trim().ToLowerInvariant();

        return t switch
        {
            "tr" or "trabalho" => "Trabalho",
            "fo" or "folga" => "Folga",
            "dm" or "domingo" => "Folga",
            "fe" or "feriado" or "feriadotrabalhado" => "FeriadoTrabalhado",
            "af" or "afastamento" or "licenca" or "atestado" => "Afastamento",
            _ => rawTipo
        };
    }

    private static EscalaDiaDto ToEscalaDiaDto(
        EscalaDia dia,
        Dictionary<int, Colaborador> colabsMap,
        Dictionary<int, Turno> turnosMap,
        Dictionary<int, Setor> setoresMap)
    {
        colabsMap.TryGetValue(dia.ColaboradorId, out var colab);
        int setorId = colab?.SetorId ?? 0;
        setoresMap.TryGetValue(setorId, out var setor);
        Turno? turno = dia.TurnoId.HasValue && turnosMap.TryGetValue(dia.TurnoId.Value, out var t) ? t : null;

        DateTime.TryParseExact(dia.Data, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date);

        string sigla;
        double horas;
        string corHex;
        string tipoClass;

        var tipo = dia.Tipo ?? "Trabalho";

        if (tipo.Equals("Afastamento", StringComparison.OrdinalIgnoreCase) ||
            tipo.Equals("Af", StringComparison.OrdinalIgnoreCase) ||
            tipo.Equals("Licenca", StringComparison.OrdinalIgnoreCase) ||
            tipo.Equals("Atestado", StringComparison.OrdinalIgnoreCase))
        {
            sigla = "Af";
            horas = 0.0;
            corHex = "#EC4899"; // Rosa / Magenta neon
            tipoClass = "cell-afastamento";
        }
        else if (tipo.Equals("FeriadoTrabalhado", StringComparison.OrdinalIgnoreCase) ||
            tipo.Equals("Fe", StringComparison.OrdinalIgnoreCase) ||
            tipo.Equals("Feriado", StringComparison.OrdinalIgnoreCase))
        {
            sigla = "Fe";
            if (date.DayOfWeek == DayOfWeek.Saturday && turno?.PossuiHorarioSabado == true && turno.CargaHorariaSabado.HasValue)
            {
                horas = turno.CargaHorariaSabado.Value;
            }
            else
            {
                horas = turno?.CargaHoraria ?? 7.33;
            }
            corHex = "#EF4444"; // Vermelho
            tipoClass = "cell-feriado";
        }
        else if (tipo.Equals("Folga", StringComparison.OrdinalIgnoreCase) ||
                 tipo.Equals("Fo", StringComparison.OrdinalIgnoreCase) ||
                 tipo.Equals("Domingo", StringComparison.OrdinalIgnoreCase) ||
                 tipo.Equals("Dm", StringComparison.OrdinalIgnoreCase))
        {
            if (date.DayOfWeek == DayOfWeek.Sunday ||
                tipo.Equals("Domingo", StringComparison.OrdinalIgnoreCase) ||
                tipo.Equals("Dm", StringComparison.OrdinalIgnoreCase))
            {
                sigla = "Dm";
                horas = 0.0;
                corHex = "#8B5CF6"; // Roxo (Domingo de folga)
                tipoClass = "cell-domingo";
            }
            else
            {
                sigla = "Fo";
                horas = 0.0;
                corHex = "#10B981"; // Verde (Folga normal)
                tipoClass = "cell-folga";
            }
        }
        else
        {
            sigla = "Tr";
            if (date.DayOfWeek == DayOfWeek.Saturday && turno?.PossuiHorarioSabado == true && turno.CargaHorariaSabado.HasValue)
            {
                horas = turno.CargaHorariaSabado.Value;
            }
            else
            {
                horas = turno?.CargaHoraria ?? 7.33;
            }
            corHex = "#3B82F6"; // Azul (Trabalho)
            tipoClass = "cell-trabalho";
        }

        return new EscalaDiaDto
        {
            Id = dia.Id,
            EscalaMesId = dia.EscalaMesId,
            ColaboradorId = dia.ColaboradorId,
            ColaboradorNome = dia.ColaboradorNome ?? colab?.Nome ?? $"Colaborador {dia.ColaboradorId}",
            SetorId = setorId,
            SetorNome = setor?.Nome ?? (colab?.SetorNome ?? $"Setor {setorId}"),
            Data = dia.Data,
            Tipo = dia.Tipo ?? "Trabalho",
            TurnoId = dia.TurnoId,
            TurnoNome = dia.TurnoNome ?? turno?.Nome,
            FreelancerId = dia.FreelancerId,
            FreelancerNome = dia.FreelancerNome,
            IsManualOverride = dia.IsManualOverride,
            Sigla = sigla,
            Horas = horas,
            CorHex = corHex,
            TipoClass = tipoClass,
            MotivoAfastamento = dia.MotivoAfastamento,
            DetalheAfastamento = dia.DetalheAfastamento,
            DocumentoNome = dia.DocumentoNome,
            DocumentoBase64 = dia.DocumentoBase64
        };
    }

    private static List<SetorEscalaDto> GroupBySetor(
        List<EscalaDiaDto> diasDto,
        Dictionary<int, Setor> setoresMap,
        Dictionary<int, Colaborador> colabsMap)
    {
        var result = new List<SetorEscalaDto>();

        var groupedBySetor = diasDto.GroupBy(d => d.SetorId);
        foreach (var sg in groupedBySetor)
        {
            setoresMap.TryGetValue(sg.Key, out var setor);
            var setorDto = new SetorEscalaDto
            {
                SetorId = sg.Key,
                SetorNome = setor?.Nome ?? $"Setor {sg.Key}",
                MaxFolgasSimultaneas = setor?.MaxFolgasSimultaneas ?? 1
            };

            var colabGroup = sg.GroupBy(d => d.ColaboradorId);
            foreach (var cg in colabGroup)
            {
                colabsMap.TryGetValue(cg.Key, out var colab);
                var daysList = cg.OrderBy(d => d.Data).ToList();

                var colabDto = new ColaboradorEscalaDto
                {
                    ColaboradorId = cg.Key,
                    ColaboradorNome = daysList[0].ColaboradorNome,
                    Matricula = colab?.Matricula,
                    Dias = daysList,
                    TotalFolgas = daysList.Count(d => d.Sigla == "Fo" || d.Sigla == "Dm"),
                    DomingosFolga = daysList.Count(d => d.Sigla == "Dm"),
                    TotalHoras = daysList.Sum(d => d.Horas)
                };

                setorDto.Colaboradores.Add(colabDto);
            }

            result.Add(setorDto);
        }

        return result;
    }

    private static List<AlertaDesfalque> CalculateAlertas(
        List<EscalaDiaDto> diasDto,
        Dictionary<int, Setor> setores,
        List<Feriado> feriados,
        List<HorarioFuncionamento> horarios)
    {
        var alertas = new List<AlertaDesfalque>();
        var feriadosMap = feriados.ToDictionary(f => f.Data, f => f);
        var horariosMap = CalendarioFuncionamento.BuildHorariosMap(horarios);
        var daysGrouped = diasDto.GroupBy(d => d.Data);

        foreach (var dayGroup in daysGrouped)
        {
            var dateStr = dayGroup.Key;
            if (!DateTime.TryParseExact(dateStr, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var dataDoDia))
            {
                continue;
            }
            if (!CalendarioFuncionamento.EhDiaAberto(dataDoDia, feriadosMap, horariosMap)) continue;

            var sectorGroups = dayGroup.GroupBy(d => d.SetorId);
            foreach (var sg in sectorGroups)
            {
                var setor = setores.TryGetValue(sg.Key, out var s)
                    ? s
                    : new Setor { Id = sg.Key, Nome = $"Setor {sg.Key}", MaxFolgasSimultaneas = 1 };

                int folgasCount = sg.Count(d => d.Sigla == "Fo" || d.Sigla == "Dm");
                int afastamentosCount = sg.Count(d => d.Sigla == "Af");
                int freelancersAlocados = sg.Count(d => d.FreelancerId.HasValue);
                int maxPermitido = setor.MaxFolgasSimultaneas;

                bool atingeLimiteComAfastamento = folgasCount >= maxPermitido && sg.Any(d => d.Sigla == "Af" && !d.FreelancerId.HasValue);
                bool excedeTetoFolgas = folgasCount > maxPermitido;

                if (excedeTetoFolgas || atingeLimiteComAfastamento)
                {
                    int deficitFolgas = Math.Max(0, folgasCount - maxPermitido);
                    int afastamentosSemFree = sg.Count(d => d.Sigla == "Af" && !d.FreelancerId.HasValue);
                    int deficitTotal = deficitFolgas + afastamentosSemFree;
                    int freelancersNecessarios = Math.Max(0, deficitTotal - freelancersAlocados);
                    if (atingeLimiteComAfastamento && freelancersNecessarios == 0 && afastamentosSemFree > 0)
                    {
                        freelancersNecessarios = afastamentosSemFree;
                    }

                    if (freelancersNecessarios > 0)
                    {
                        string mensagem;
                        if (atingeLimiteComAfastamento)
                        {
                            mensagem = $"Setor '{setor.Nome}' atingiu o limite de {maxPermitido} folga(s) e possui {afastamentosSemFree} afastamento(s)/atestado(s) sem cobertura em {dateStr}. Necessário alocar {freelancersNecessarios} freelancer(s).";
                        }
                        else
                        {
                            mensagem = $"Setor '{setor.Nome}' possui {folgasCount} folgas em {dateStr}, excedendo o limite de {maxPermitido}. Necessário {freelancersNecessarios} freelancer(s).";
                        }

                        alertas.Add(new AlertaDesfalque
                        {
                            SetorId = setor.Id,
                            SetorNome = setor.Nome,
                            Data = dateStr,
                            FolgasCount = folgasCount,
                            MaxPermitido = maxPermitido,
                            FreelancersNecessarios = freelancersNecessarios,
                            Mensagem = mensagem
                        });
                    }
                }
            }
        }

        return alertas;
    }
}

// -------------------------------------------------------------
// DTOs
// -------------------------------------------------------------

public class GerarEscalaRequest
{
    public int Ano { get; set; }
    public int Mes { get; set; }
}

public class AjustarDiaRequest
{
    public int? EscalaDiaId { get; set; }
    public int? Id { get; set; }
    public string Tipo { get; set; } = string.Empty;
    public int? TurnoId { get; set; }
    public string? MotivoAfastamento { get; set; }
    public string? DetalheAfastamento { get; set; }
    public string? DocumentoNome { get; set; }
    public string? DocumentoBase64 { get; set; }
}

public class ImportarCsvRequest
{
    public string? CsvContent { get; set; }
}

public class AlocarFreelancerRequest
{
    public int? EscalaDiaId { get; set; }
    public int? Id { get; set; }
    public int? FreelancerId { get; set; }
}

public class EscalaDiaDto
{
    public int Id { get; set; }
    public int EscalaMesId { get; set; }
    public int ColaboradorId { get; set; }
    public string ColaboradorNome { get; set; } = string.Empty;
    public int SetorId { get; set; }
    public string? SetorNome { get; set; }
    public string Data { get; set; } = string.Empty;
    public string Tipo { get; set; } = string.Empty;
    public int? TurnoId { get; set; }
    public string? TurnoNome { get; set; }
    public int? FreelancerId { get; set; }
    public string? FreelancerNome { get; set; }
    public bool IsManualOverride { get; set; }

    // Periodic Table Integration
    public string Sigla { get; set; } = string.Empty; // "Tr", "Fo", "Dm", "Fe", "Af"
    public double Horas { get; set; }
    public string CorHex { get; set; } = string.Empty;
    public string TipoClass { get; set; } = string.Empty;

    // Afastamento & Anexos
    public string? MotivoAfastamento { get; set; }
    public string? DetalheAfastamento { get; set; }
    public string? DocumentoNome { get; set; }
    public bool TemDocumento => !string.IsNullOrEmpty(DocumentoBase64);
    public string? DocumentoBase64 { get; set; }
}

public class SetorEscalaDto
{
    public int SetorId { get; set; }
    public string SetorNome { get; set; } = string.Empty;
    public int MaxFolgasSimultaneas { get; set; }
    public List<ColaboradorEscalaDto> Colaboradores { get; set; } = new();
}

public class ColaboradorEscalaDto
{
    public int ColaboradorId { get; set; }
    public string ColaboradorNome { get; set; } = string.Empty;
    public string? Matricula { get; set; }
    public List<EscalaDiaDto> Dias { get; set; } = new();
    public int TotalFolgas { get; set; }
    public int DomingosFolga { get; set; }
    public double TotalHoras { get; set; }
}
