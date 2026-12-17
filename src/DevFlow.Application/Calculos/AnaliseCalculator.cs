using DevFlow.Application.Dtos;
using DevFlow.Domain.Entities;
using DevFlow.Domain.Enums;
using DevFlow.Domain.Rules;

namespace DevFlow.Application.Calculos;

/// <summary>Números da tela de Análises para um mês.</summary>
public static class AnaliseCalculator
{
    public const int MesesNoGrafico = 6;

    public static AnaliseMesDto Calcular(IReadOnlyCollection<Card> cards, int ano, int mes, DateTime agoraUtc, TimeZoneInfo fuso)
    {
        var ativos = cards.Where(c => !c.IsDeleted).ToList();
        var finalizados = FinalizadosNoMes(ativos, ano, mes, fuso);

        return new AnaliseMesDto(
            ano,
            mes,
            finalizados.Count,
            finalizados.Count(c => c.Tipo == TipoCard.NovoDesenvolvimento),
            finalizados.Count(c => c.Tipo == TipoCard.Correcao),
            ativos.Count(c => c.Etapa == Etapa.EmEspera),
            ativos.Count(c => c.Etapa == Etapa.EmDesenvolvimento),
            ativos.Count(c => c.Etapa == Etapa.EmHomologacao),
            PorSituacao(ativos, finalizados, TipoCard.NovoDesenvolvimento),
            PorSituacao(ativos, finalizados, TipoCard.Correcao),
            UltimosMeses(ativos, ano, mes, fuso));
    }

    public static List<Card> FinalizadosNoMes(IEnumerable<Card> cards, int ano, int mes, TimeZoneInfo fuso)
    {
        var periodo = Periodo.Mes(ano, mes);
        return cards
            .Where(c => !c.IsDeleted && c.Etapa == Etapa.Finalizados && periodo.Contem(c.FinishedAt, fuso))
            .ToList();
    }

    /// <summary>Quantos cards do tipo estão em cada etapa agora, mais os finalizados no mês.</summary>
    private static List<BarraDto> PorSituacao(List<Card> ativos, List<Card> finalizados, TipoCard tipo) =>
    [
        .. EtapaExtensions.EmAndamento.Select(e => new BarraDto(e.Nome(), ativos.Count(c => c.Etapa == e && c.Tipo == tipo))),
        new BarraDto("Finalizados no mês", finalizados.Count(c => c.Tipo == tipo)),
    ];

    /// <summary>Finalizados por tipo nos 6 meses que terminam no mês escolhido (do mais antigo para o mais novo).</summary>
    private static List<MesTipoDto> UltimosMeses(List<Card> ativos, int ano, int mes, TimeZoneInfo fuso)
    {
        var fim = new DateOnly(ano, mes, 1);
        return Enumerable.Range(0, MesesNoGrafico)
            .Select(i => fim.AddMonths(i - (MesesNoGrafico - 1)))
            .Select(m =>
            {
                var doMes = FinalizadosNoMes(ativos, m.Year, m.Month, fuso);
                var rotulo = Datas.NomeMes(m.Month)[..3].ToLowerInvariant() + (m.Month == 1 || m == fim.AddMonths(1 - MesesNoGrafico) ? $"/{m.Year % 100:00}" : "");
                return new MesTipoDto(
                    rotulo,
                    doMes.Count(c => c.Tipo == TipoCard.NovoDesenvolvimento),
                    doMes.Count(c => c.Tipo == TipoCard.Correcao));
            })
            .ToList();
    }
}
