using DevFlow.Application.Dtos;
using DevFlow.Domain.Entities;
using DevFlow.Domain.Enums;
using DevFlow.Domain.Rules;

namespace DevFlow.Application.Calculos;

/// <summary>Números da tela de Análises para um mês.</summary>
public static class AnaliseCalculator
{
    public static AnaliseMesDto Calcular(IReadOnlyCollection<Card> cards, int ano, int mes, DateTime agoraUtc, TimeZoneInfo fuso)
    {
        var periodo = Periodo.Mes(ano, mes);
        var ativos = cards.Where(c => !c.IsDeleted).ToList();

        var finalizados = ativos
            .Where(c => c.Etapa == Etapa.Finalizados && periodo.Contem(c.FinishedAt, fuso))
            .ToList();
        var chamados = finalizados.Where(c => c.TeveChamado).ToList();

        double? media = finalizados.Count == 0
            ? null
            : Math.Round(finalizados.Average(c => TempoCalculator.DiasTotal(c, agoraUtc, fuso)), 1);

        var porModulo = finalizados
            .SelectMany(CardMapper.NomesModulos)
            .GroupBy(nome => nome)
            .Select(g => new BarraDto(g.Key, g.Count()))
            .OrderByDescending(b => b.Valor).ThenBy(b => b.Rotulo)
            .ToList();

        var porEmpresa = chamados
            .GroupBy(c => string.IsNullOrWhiteSpace(c.Empresa?.Nome) ? "Sem empresa" : c.Empresa!.Nome)
            .Select(g => new BarraDto(g.Key, g.Count()))
            .OrderByDescending(b => b.Valor).ThenBy(b => b.Rotulo)
            .ToList();

        var porEtapa = EtapaExtensions.Todas
            .Select(e => new BarraDto(
                e == Etapa.Finalizados ? "Finalizados (todos)" : e.Nome(),
                ativos.Count(c => c.Etapa == e)))
            .ToList();

        return new AnaliseMesDto(
            ano,
            mes,
            finalizados.Count,
            chamados.Count,
            finalizados.Count(c => c.Tipo == TipoCard.NovoDesenvolvimento),
            finalizados.Count(c => c.Tipo == TipoCard.Correcao),
            ativos.Count(c => periodo.Contem(c.CreatedAt, fuso)),
            media,
            porModulo,
            porEmpresa,
            porEtapa);
    }
}
