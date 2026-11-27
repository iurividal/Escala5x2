using System.Globalization;
using System.Text;
using Escala5x2.App.Models;

namespace Escala5x2.App.Services;

public record ImportLinhaErro(int Linha, string Mensagem);

public record ImportResultado(int TotalLinhas, List<Colaborador> Validos, List<ImportLinhaErro> Erros);

public static class ColaboradorCsvImporter
{
    private static readonly Dictionary<string, int> DiasSemanaMap = new(StringComparer.OrdinalIgnoreCase)
    {
        ["0"] = 0,
        ["domingo"] = 0,
        ["1"] = 1,
        ["segunda"] = 1,
        ["segunda-feira"] = 1,
        ["2"] = 2,
        ["terca"] = 2,
        ["terça"] = 2,
        ["terca-feira"] = 2,
        ["terça-feira"] = 2,
        ["3"] = 3,
        ["quarta"] = 3,
        ["quarta-feira"] = 3,
        ["4"] = 4,
        ["quinta"] = 4,
        ["quinta-feira"] = 4,
        ["5"] = 5,
        ["sexta"] = 5,
        ["sexta-feira"] = 5,
        ["6"] = 6,
        ["sabado"] = 6,
        ["sábado"] = 6,
    };

    public static ImportResultado Parse(
        string csvContent,
        IReadOnlyDictionary<string, Setor> setoresPorNome,
        IReadOnlyDictionary<string, Turno> turnosPorNome)
    {
        var validos = new List<Colaborador>();
        var erros = new List<ImportLinhaErro>();

        if (string.IsNullOrWhiteSpace(csvContent))
        {
            return new ImportResultado(0, validos, erros);
        }

        var linhas = csvContent
            .Replace("\r\n", "\n")
            .Replace("\r", "\n")
            .Split('\n')
            .Where(l => !string.IsNullOrWhiteSpace(l))
            .ToList();

        if (linhas.Count == 0)
        {
            return new ImportResultado(0, validos, erros);
        }

        var header = linhas[0];
        var delimiter = header.Count(c => c == ';') >= header.Count(c => c == ',') ? ';' : ',';

        var dadosLinhas = linhas.Skip(1).ToList();

        for (int i = 0; i < dadosLinhas.Count; i++)
        {
            var numeroLinha = i + 2; // +1 pelo cabeçalho, +1 por ser 1-based
            var partes = dadosLinhas[i].Split(delimiter).Select(p => p.Trim()).ToArray();

            string Get(int idx) => idx < partes.Length ? partes[idx] : string.Empty;

            var nome = Get(0);
            var matricula = Get(1);
            var telefone = Get(2);
            var setorNome = Get(3);
            var turnoNome = Get(4);
            var folga1Str = Get(5);
            var folga2Str = Get(6);
            var ativoStr = Get(7);

            if (string.IsNullOrWhiteSpace(nome))
            {
                erros.Add(new ImportLinhaErro(numeroLinha, "Nome é obrigatório."));
                continue;
            }

            if (string.IsNullOrWhiteSpace(setorNome))
            {
                erros.Add(new ImportLinhaErro(numeroLinha, "Setor é obrigatório."));
                continue;
            }

            if (!setoresPorNome.TryGetValue(setorNome, out var setor))
            {
                erros.Add(new ImportLinhaErro(numeroLinha, $"Setor '{setorNome}' não encontrado. Cadastre o setor antes de importar."));
                continue;
            }

            int? turnoId = null;
            if (!string.IsNullOrWhiteSpace(turnoNome))
            {
                if (!turnosPorNome.TryGetValue(turnoNome, out var turno))
                {
                    erros.Add(new ImportLinhaErro(numeroLinha, $"Turno '{turnoNome}' não encontrado. Cadastre o turno antes de importar."));
                    continue;
                }
                turnoId = turno.Id;
            }

            if (!TryParseDiaSemana(folga1Str, out var diaFolgaFixo1))
            {
                erros.Add(new ImportLinhaErro(numeroLinha, $"Valor de 1ª folga fixa inválido: '{folga1Str}'. Use Domingo, Segunda, Terca, Quarta, Quinta, Sexta, Sabado ou deixe em branco."));
                continue;
            }

            if (!TryParseDiaSemana(folga2Str, out var diaFolgaFixo2))
            {
                erros.Add(new ImportLinhaErro(numeroLinha, $"Valor de 2ª folga fixa inválido: '{folga2Str}'. Use Domingo, Segunda, Terca, Quarta, Quinta, Sexta, Sabado ou deixe em branco."));
                continue;
            }

            if (!TryParseAtivo(ativoStr, out var ativo))
            {
                erros.Add(new ImportLinhaErro(numeroLinha, $"Valor de 'Ativo' inválido: '{ativoStr}'. Use Sim ou Não."));
                continue;
            }

            validos.Add(new Colaborador
            {
                Nome = nome,
                Matricula = string.IsNullOrWhiteSpace(matricula) ? null : matricula,
                Telefone = string.IsNullOrWhiteSpace(telefone) ? null : telefone,
                SetorId = setor.Id,
                TurnoPadraoId = turnoId,
                DiaFolgaFixo1 = diaFolgaFixo1,
                DiaFolgaFixo2 = diaFolgaFixo2,
                Ativo = ativo
            });
        }

        return new ImportResultado(dadosLinhas.Count, validos, erros);
    }

    private static bool TryParseDiaSemana(string valor, out int? dia)
    {
        dia = null;
        if (string.IsNullOrWhiteSpace(valor) || valor.Equals("rotativa", StringComparison.OrdinalIgnoreCase) || valor.Equals("rotativo", StringComparison.OrdinalIgnoreCase) || valor.Equals("nenhuma", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (DiasSemanaMap.TryGetValue(valor, out var diaResolvido))
        {
            dia = diaResolvido;
            return true;
        }

        return false;
    }

    private static bool TryParseAtivo(string valor, out bool ativo)
    {
        ativo = true;
        if (string.IsNullOrWhiteSpace(valor))
        {
            return true;
        }

        switch (valor.Trim().ToLowerInvariant())
        {
            case "sim":
            case "true":
            case "1":
            case "ativo":
                ativo = true;
                return true;
            case "nao":
            case "não":
            case "false":
            case "0":
            case "inativo":
                ativo = false;
                return true;
            default:
                return false;
        }
    }

    public static string GerarModeloCsv()
    {
        var sb = new StringBuilder();
        sb.AppendLine("Nome;Matricula;Telefone;Setor;TurnoPadrao;FolgaFixa1;FolgaFixa2;Ativo");
        sb.AppendLine("Maria da Silva;0001;(11) 99999-0000;BALCAO;Turno Manha;;;Sim");
        sb.AppendLine("Joao Pereira;0002;(11) 98888-0000;ESTOQUE;Turno Tarde;Domingo;;Sim");
        return sb.ToString();
    }
}
