using DevFlow.Domain.Entities;
using DevFlow.Domain.Enums;
using DevFlow.Tests.Support;

namespace DevFlow.Tests.Domain;

public class CardRegrasTests
{
    private static readonly Guid Dono = Guid.NewGuid();

    [Fact]
    public void Criar_grava_etapa_inicial_no_historico()
    {
        var agora = Fuso.Local(2026, 12, 14, 17, 10);

        var card = Card.Criar("Nova tela", TipoCard.NovoDesenvolvimento, Etapa.EmEspera, Dono, agora);

        var h = Assert.Single(card.Historico);
        Assert.Equal(Etapa.EmEspera, h.Etapa);
        Assert.Equal(agora, h.EntrouEm);
        Assert.Equal(agora, card.CreatedAt);
        Assert.Null(card.FinishedAt);
        Assert.Equal(Dono, card.OwnerUserId);
    }

    [Fact]
    public void Criar_sem_titulo_falha()
    {
        Assert.Throws<ArgumentException>(() =>
            Card.Criar("  ", TipoCard.Correcao, Etapa.EmEspera, Dono, DateTime.UtcNow));
    }

    [Fact]
    public void Mover_para_finalizados_preenche_FinishedAt_e_grava_historico()
    {
        var card = Card.Criar("X", TipoCard.Correcao, Etapa.EmHomologacao, Dono, Fuso.Local(2026, 12, 10));
        var agora = Fuso.Local(2026, 12, 15, 17, 10);

        var moveu = card.MoverPara(Etapa.Finalizados, agora);

        Assert.True(moveu);
        Assert.Equal(Etapa.Finalizados, card.Etapa);
        Assert.Equal(agora, card.FinishedAt);
        Assert.Equal(2, card.Historico.Count);
        Assert.Equal(Etapa.Finalizados, card.Historico[^1].Etapa);
        Assert.Equal(agora, card.Historico[^1].EntrouEm);
    }

    [Fact]
    public void Tirar_de_finalizados_limpa_FinishedAt_e_grava_historico()
    {
        var card = Card.Criar("X", TipoCard.Correcao, Etapa.EmHomologacao, Dono, Fuso.Local(2026, 12, 10));
        card.MoverPara(Etapa.Finalizados, Fuso.Local(2026, 12, 11));

        card.MoverPara(Etapa.EmDesenvolvimento, Fuso.Local(2026, 12, 12));

        Assert.Null(card.FinishedAt);
        Assert.Equal(Etapa.EmDesenvolvimento, card.Etapa);
        Assert.Equal(3, card.Historico.Count);
        Assert.Equal(Etapa.EmDesenvolvimento, card.Historico[^1].Etapa);
    }

    [Fact]
    public void Mover_para_mesma_etapa_nao_faz_nada()
    {
        var card = Card.Criar("X", TipoCard.Correcao, Etapa.EmEspera, Dono, Fuso.Local(2026, 12, 10));

        Assert.False(card.MoverPara(Etapa.EmEspera, Fuso.Local(2026, 12, 11)));
        Assert.Single(card.Historico);
    }

    [Theory]
    [InlineData(Etapa.EmEspera, null, Etapa.EmDesenvolvimento)]
    [InlineData(Etapa.EmDesenvolvimento, Etapa.EmEspera, Etapa.EmHomologacao)]
    [InlineData(Etapa.Finalizados, Etapa.EmHomologacao, null)]
    public void Etapas_vizinhas(Etapa etapa, Etapa? anterior, Etapa? proxima)
    {
        Assert.Equal(anterior, etapa.Anterior());
        Assert.Equal(proxima, etapa.Proxima());
    }

    [Theory]
    [InlineData("1100", "#1100")]
    [InlineData("#1100", "#1100")]
    [InlineData("https://dev.azure.com/pr/1", "https://dev.azure.com/pr/1")]
    public void Pull_request_formatado(string valor, string esperado)
    {
        Assert.Equal(esperado, PullRequest.Formatar(valor));
    }
}
