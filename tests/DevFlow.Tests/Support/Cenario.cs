using DevFlow.Domain.Entities;
using DevFlow.Domain.Enums;

namespace DevFlow.Tests.Support;

/// <summary>Cenário do exemplo de relatório do enunciado (semana de 14 a 20/12/2026).</summary>
public static class Cenario
{
    public static readonly Guid Dono = Guid.NewGuid();
    public static readonly DateTime Agora = Fuso.Local(2026, 12, 16, 17, 10);

    public static Projeto Frota { get; } = new() { Nome = "WR.Frota", Ordem = 2 };
    public static Projeto Fiscal { get; } = new() { Nome = "WR.Fiscal", Ordem = 4 };
    public static Empresa LogBR { get; } = new() { Nome = "LogBR" };
    public static Empresa TransportesSilva { get; } = new() { Nome = "Transportes Silva" };

    public static Card RateioFrota()
    {
        var c = Card.Criar("Corrigir rateio de frota", TipoCard.Correcao, Etapa.EmHomologacao, Dono, Fuso.Local(2026, 12, 10, 17, 10));
        c.Descricao = "...";
        c.Observacao = "...";
        c.Origem = OrigemCard.Chamado;
        c.NumeroChamado = "47001";
        c.Empresa = LogBR;
        c.Projetos.Add(new CardProjeto { CardId = c.Id, ProjetoId = Frota.Id, Projeto = Frota });
        c.PullRequests.Add(new PullRequest { CardId = c.Id, Valor = "1100" });
        c.MoverPara(Etapa.Finalizados, Fuso.Local(2026, 12, 15, 17, 10));
        return c;
    }

    public static Card TelaMotoristas() =>
        Card.Criar("Nova tela de motoristas", TipoCard.NovoDesenvolvimento, Etapa.EmEspera, Dono, Fuso.Local(2026, 12, 14, 17, 10));

    public static Card Icms()
    {
        var c = Card.Criar("Ajustar cálculo de ICMS no CT-e", TipoCard.Correcao, Etapa.EmDesenvolvimento, Dono, Fuso.Local(2026, 12, 8, 9, 0));
        c.Origem = OrigemCard.Chamado;
        c.NumeroChamado = "48213";
        c.Empresa = TransportesSilva;
        c.Projetos.Add(new CardProjeto { CardId = c.Id, ProjetoId = Fiscal.Id, Projeto = Fiscal });
        return c;
    }

    public static List<Card> Todos() => [RateioFrota(), TelaMotoristas(), Icms()];
}
