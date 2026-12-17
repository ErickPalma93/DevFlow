using DevFlow.Application.Calculos;
using DevFlow.Application.Dtos;
using DevFlow.Domain.Entities;
using DevFlow.Domain.Enums;
using DevFlow.Tests.Support;

namespace DevFlow.Tests.Application;

public class AnaliseCalculatorTests
{
    private static Card Finalizado(string titulo, TipoCard tipo, DateTime fim)
    {
        var c = Card.Criar(titulo, tipo, Etapa.EmDesenvolvimento, Cenario.Dono, fim.AddDays(-3));
        c.MoverPara(Etapa.Finalizados, fim);
        return c;
    }

    private static Card NaEtapa(TipoCard tipo, Etapa etapa) =>
        Card.Criar("x", tipo, etapa, Cenario.Dono, Fuso.Local(2026, 12, 1));

    [Fact]
    public void Numeros_do_mes()
    {
        var cards = new List<Card>
        {
            // Finalizados em dezembro
            Finalizado("A", TipoCard.Correcao, Fuso.Local(2026, 12, 5)),
            Finalizado("B", TipoCard.Correcao, Fuso.Local(2026, 12, 8)),
            Finalizado("C", TipoCard.NovoDesenvolvimento, Fuso.Local(2026, 12, 11)),
            // Finalizados em meses anteriores
            Finalizado("D", TipoCard.Correcao, Fuso.Local(2026, 11, 30, 23, 0)),
            Finalizado("E", TipoCard.NovoDesenvolvimento, Fuso.Local(2026, 7, 2)),
            Finalizado("F", TipoCard.NovoDesenvolvimento, Fuso.Local(2026, 6, 30)), // fora dos 6 meses
            // Em andamento
            NaEtapa(TipoCard.NovoDesenvolvimento, Etapa.EmEspera),
            NaEtapa(TipoCard.Correcao, Etapa.EmEspera),
            NaEtapa(TipoCard.Correcao, Etapa.EmDesenvolvimento),
            NaEtapa(TipoCard.NovoDesenvolvimento, Etapa.EmHomologacao),
        };
        var excluido = Finalizado("G", TipoCard.Correcao, Fuso.Local(2026, 12, 2));
        excluido.IsDeleted = true;
        cards.Add(excluido);

        var a = AnaliseCalculator.Calcular(cards, 2026, 12, Cenario.Agora, Fuso.Brasilia);

        Assert.Equal(3, a.Finalizados);
        Assert.Equal(1, a.FinalizadosNovos);
        Assert.Equal(2, a.FinalizadosCorrecoes);
        Assert.Equal(2, a.EmEspera);
        Assert.Equal(1, a.EmDesenvolvimento);
        Assert.Equal(1, a.EmHomologacao);
        Assert.Equal(4, a.EmAndamento);
        Assert.Equal(
            [new("Em Espera", 1), new("Em Desenvolvimento", 0), new("Em Homologação", 1), new("Finalizados no mês", 1)],
            a.Novos);
        Assert.Equal(
            [new("Em Espera", 1), new("Em Desenvolvimento", 1), new("Em Homologação", 0), new("Finalizados no mês", 2)],
            a.Correcoes);
        Assert.Equal(
            [
                new MesTipoDto("jul/26", 1, 0),
                new MesTipoDto("ago", 0, 0),
                new MesTipoDto("set", 0, 0),
                new MesTipoDto("out", 0, 0),
                new MesTipoDto("nov", 0, 1),
                new MesTipoDto("dez", 1, 2),
            ],
            a.UltimosMeses);
    }

    [Fact]
    public void Ultimos_meses_atravessam_a_virada_do_ano()
    {
        var a = AnaliseCalculator.Calcular([Finalizado("A", TipoCard.Correcao, Fuso.Local(2027, 1, 10))], 2027, 2, Cenario.Agora, Fuso.Brasilia);

        Assert.Equal(["set/26", "out", "nov", "dez", "jan/27", "fev"], a.UltimosMeses.Select(m => m.Rotulo));
        Assert.Equal(1, a.UltimosMeses.Single(m => m.Rotulo == "jan/27").Correcoes);
        Assert.Equal(0, a.Finalizados);
    }

    [Fact]
    public void Mes_vazio()
    {
        var a = AnaliseCalculator.Calcular([], 2026, 12, Cenario.Agora, Fuso.Brasilia);

        Assert.Equal(0, a.Finalizados);
        Assert.Equal(0, a.EmAndamento);
        Assert.All(a.Novos.Concat(a.Correcoes), b => Assert.Equal(0, b.Valor));
        Assert.Equal(6, a.UltimosMeses.Count);
    }
}
