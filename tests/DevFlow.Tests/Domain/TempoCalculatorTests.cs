using DevFlow.Domain.Entities;
using DevFlow.Domain.Enums;
using DevFlow.Domain.Rules;
using DevFlow.Tests.Support;

namespace DevFlow.Tests.Domain;

public class TempoCalculatorTests
{
    private static readonly TimeZoneInfo Tz = Fuso.Brasilia;

    private static Card NovoCard(DateTime criadoEm, Etapa etapa = Etapa.EmEspera) =>
        Card.Criar("Card", TipoCard.NovoDesenvolvimento, etapa, Guid.NewGuid(), criadoEm);

    [Fact]
    public void Dias_na_etapa_hoje_quando_entrou_no_mesmo_dia_local()
    {
        var card = NovoCard(Fuso.Local(2026, 12, 16, 8, 0));
        var agora = Fuso.Local(2026, 12, 16, 23, 59);

        Assert.Equal(0, TempoCalculator.DiasNaEtapaAtual(card, agora, Tz));
        Assert.Equal("hoje", TempoCalculator.FormatarDias(0));
    }

    [Fact]
    public void Dias_na_etapa_conta_dias_de_calendario_no_fuso_local()
    {
        // 22:00 local do dia 15 = 01:00 UTC do dia 16. Mesmo assim, no fuso local, é "ontem".
        var card = NovoCard(Fuso.Local(2026, 12, 15, 22, 0));
        var agora = Fuso.Local(2026, 12, 16, 8, 0);

        Assert.Equal(1, TempoCalculator.DiasNaEtapaAtual(card, agora, Tz));
        Assert.Equal("1 dia", TempoCalculator.FormatarDias(1));
        Assert.Equal("5 dias", TempoCalculator.FormatarDias(5));
    }

    [Fact]
    public void Dias_na_etapa_usa_a_ultima_entrada_do_historico()
    {
        var card = NovoCard(Fuso.Local(2026, 12, 1));
        card.MoverPara(Etapa.EmDesenvolvimento, Fuso.Local(2026, 12, 8));

        Assert.Equal(8, TempoCalculator.DiasNaEtapaAtual(card, Fuso.Local(2026, 12, 16), Tz));
    }

    [Fact]
    public void Alerta_com_7_dias_ou_mais_exceto_finalizados()
    {
        var card = NovoCard(Fuso.Local(2026, 12, 1));

        Assert.False(TempoCalculator.EstaParado(card, Fuso.Local(2026, 12, 7), Tz)); // 6 dias
        Assert.True(TempoCalculator.EstaParado(card, Fuso.Local(2026, 12, 8), Tz));  // 7 dias

        card.MoverPara(Etapa.Finalizados, Fuso.Local(2026, 12, 2));
        Assert.False(TempoCalculator.EstaParado(card, Fuso.Local(2026, 12, 30), Tz));
    }

    [Fact]
    public void Tempo_por_etapa_soma_intervalos_do_historico()
    {
        var card = NovoCard(Fuso.Local(2026, 12, 1, 9, 0));
        card.MoverPara(Etapa.EmDesenvolvimento, Fuso.Local(2026, 12, 3, 9, 0));  // espera: 2 dias
        card.MoverPara(Etapa.EmEspera, Fuso.Local(2026, 12, 4, 9, 0));           // dev: 1 dia
        card.MoverPara(Etapa.EmDesenvolvimento, Fuso.Local(2026, 12, 4, 21, 0)); // espera: +12 h
        card.MoverPara(Etapa.EmHomologacao, Fuso.Local(2026, 12, 6, 21, 0));     // dev: +2 dias
        card.MoverPara(Etapa.Finalizados, Fuso.Local(2026, 12, 7, 9, 0));        // homolog: 12 h

        var tempos = TempoCalculator.TempoPorEtapa(card, Fuso.Local(2026, 12, 20));

        Assert.Equal(TimeSpan.FromHours(60), tempos[Etapa.EmEspera]);
        Assert.Equal(TimeSpan.FromDays(3), tempos[Etapa.EmDesenvolvimento]);
        Assert.Equal(TimeSpan.FromHours(12), tempos[Etapa.EmHomologacao]);
        Assert.Equal(TimeSpan.Zero, tempos[Etapa.Finalizados]);
    }

    [Fact]
    public void Tempo_por_etapa_conta_etapa_atual_ate_agora()
    {
        var card = NovoCard(Fuso.Local(2026, 12, 1, 9, 0));
        card.MoverPara(Etapa.EmDesenvolvimento, Fuso.Local(2026, 12, 2, 9, 0));

        var tempos = TempoCalculator.TempoPorEtapa(card, Fuso.Local(2026, 12, 5, 9, 0));

        Assert.Equal(TimeSpan.FromDays(1), tempos[Etapa.EmEspera]);
        Assert.Equal(TimeSpan.FromDays(3), tempos[Etapa.EmDesenvolvimento]);
    }

    [Fact]
    public void Tempo_total_vai_ate_FinishedAt_ou_ate_agora()
    {
        var card = NovoCard(Fuso.Local(2026, 12, 10, 17, 10), Etapa.EmDesenvolvimento);
        var agora = Fuso.Local(2026, 12, 12, 17, 10);

        Assert.Equal(TimeSpan.FromDays(2), TempoCalculator.TempoTotal(card, agora));

        card.MoverPara(Etapa.Finalizados, Fuso.Local(2026, 12, 15, 17, 10));
        Assert.Equal(TimeSpan.FromDays(5), TempoCalculator.TempoTotal(card, Fuso.Local(2027, 1, 1)));
        Assert.Equal(5, TempoCalculator.DiasTotal(card, Fuso.Local(2027, 1, 1), Tz));
    }

    [Theory]
    [InlineData(0, "—")]
    [InlineData(30, "menos de 1 h")]
    [InlineData(5 * 60, "5 h")]
    [InlineData(24 * 60, "1 dia")]
    [InlineData(76 * 60, "3 dias e 4 h")]
    public void Formatar_duracao(int minutos, string esperado)
    {
        Assert.Equal(esperado, TempoCalculator.FormatarDuracao(TimeSpan.FromMinutes(minutos)));
    }
}
