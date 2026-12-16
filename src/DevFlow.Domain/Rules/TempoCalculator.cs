using DevFlow.Domain.Entities;
using DevFlow.Domain.Enums;

namespace DevFlow.Domain.Rules;

/// <summary>Cálculos de tempo dos cards. Funções puras: recebem "agora" e o fuso.</summary>
public static class TempoCalculator
{
    /// <summary>A partir de quantos dias parados na mesma etapa o card ganha destaque laranja.</summary>
    public const int DiasParaAlerta = 7;

    /// <summary>Dias inteiros de calendário (no fuso local) entre duas datas UTC.</summary>
    public static int DiasEntre(DateTime inicioUtc, DateTime fimUtc, TimeZoneInfo fuso)
    {
        var dias = Datas.DiaLocal(fimUtc, fuso).DayNumber - Datas.DiaLocal(inicioUtc, fuso).DayNumber;
        return Math.Max(0, dias);
    }

    /// <summary>Dias inteiros desde a última entrada no histórico (0 = entrou hoje).</summary>
    public static int DiasNaEtapaAtual(Card card, DateTime agoraUtc, TimeZoneInfo fuso) =>
        DiasEntre(card.EntrouNaEtapaAtualEm(), agoraUtc, fuso);

    /// <summary>True quando o card está há 7 dias ou mais na mesma etapa (exceto Finalizados).</summary>
    public static bool EstaParado(Card card, DateTime agoraUtc, TimeZoneInfo fuso) =>
        card.Etapa != Etapa.Finalizados && DiasNaEtapaAtual(card, agoraUtc, fuso) >= DiasParaAlerta;

    /// <summary>
    /// Soma dos intervalos do histórico em cada etapa. O último intervalo vai até agora
    /// (para Finalizados ele não conta, pois o card já acabou).
    /// </summary>
    public static Dictionary<Etapa, TimeSpan> TempoPorEtapa(Card card, DateTime agoraUtc)
    {
        var resultado = EtapaExtensions.Todas.ToDictionary(e => e, _ => TimeSpan.Zero);
        var historico = card.HistoricoOrdenado();

        for (var i = 0; i < historico.Count; i++)
        {
            var atual = historico[i];
            DateTime fim;
            if (i + 1 < historico.Count)
                fim = historico[i + 1].EntrouEm;
            else if (atual.Etapa == Etapa.Finalizados)
                continue;
            else
                fim = agoraUtc;

            if (fim > atual.EntrouEm)
                resultado[atual.Etapa] += fim - atual.EntrouEm;
        }

        return resultado;
    }

    /// <summary>De CreatedAt até FinishedAt (ou até agora, se não terminou).</summary>
    public static TimeSpan TempoTotal(Card card, DateTime agoraUtc)
    {
        var fim = card.FinishedAt ?? agoraUtc;
        return fim > card.CreatedAt ? fim - card.CreatedAt : TimeSpan.Zero;
    }

    /// <summary>Dias de calendário do início ao fim (ou até agora).</summary>
    public static int DiasTotal(Card card, DateTime agoraUtc, TimeZoneInfo fuso) =>
        DiasEntre(card.CreatedAt, card.FinishedAt ?? agoraUtc, fuso);

    /// <summary>"hoje", "1 dia" ou "N dias".</summary>
    public static string FormatarDias(int dias) => dias switch
    {
        <= 0 => "hoje",
        1 => "1 dia",
        _ => $"{dias} dias",
    };

    /// <summary>"1 dia" / "N dias" sem o "hoje" (para totais).</summary>
    public static string FormatarQuantidadeDias(int dias) => dias == 1 ? "1 dia" : $"{Math.Max(0, dias)} dias";

    /// <summary>Duração legível: "menos de 1 h", "5 h", "1 dia", "3 dias e 4 h".</summary>
    public static string FormatarDuracao(TimeSpan duracao)
    {
        if (duracao < TimeSpan.FromHours(1))
            return duracao <= TimeSpan.Zero ? "—" : "menos de 1 h";
        if (duracao < TimeSpan.FromDays(1))
            return $"{(int)duracao.TotalHours} h";

        var dias = (int)duracao.TotalDays;
        var horas = duracao.Hours;
        var textoDias = dias == 1 ? "1 dia" : $"{dias} dias";
        return horas > 0 ? $"{textoDias} e {horas} h" : textoDias;
    }
}
