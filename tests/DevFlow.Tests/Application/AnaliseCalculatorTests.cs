using DevFlow.Application.Calculos;
using DevFlow.Domain.Entities;
using DevFlow.Domain.Enums;
using DevFlow.Tests.Support;

namespace DevFlow.Tests.Application;

public class AnaliseCalculatorTests
{
    private static Card Finalizado(string titulo, TipoCard tipo, DateTime criado, DateTime fim, Empresa? empresa = null, params Modulo[] modulos)
    {
        var c = Card.Criar(titulo, tipo, Etapa.EmDesenvolvimento, Cenario.Dono, criado);
        if (empresa is not null)
        {
            c.TeveChamado = true;
            c.Empresa = empresa;
        }
        foreach (var m in modulos)
            c.Modulos.Add(new CardModulo { CardId = c.Id, ModuloId = m.Id, Modulo = m });
        c.MoverPara(Etapa.Finalizados, fim);
        return c;
    }

    [Fact]
    public void Numeros_do_mes()
    {
        var cadastro = new Modulo { Nome = "WR.Cadastro", Ordem = 1 };
        var cards = new List<Card>
        {
            // Finalizados em dezembro
            Finalizado("A", TipoCard.Correcao, Fuso.Local(2026, 12, 1), Fuso.Local(2026, 12, 5), Cenario.LogBR, Cenario.Frota),
            Finalizado("B", TipoCard.Correcao, Fuso.Local(2026, 11, 28), Fuso.Local(2026, 12, 8), Cenario.LogBR, Cenario.Frota, cadastro),
            Finalizado("C", TipoCard.NovoDesenvolvimento, Fuso.Local(2026, 12, 10), Fuso.Local(2026, 12, 11), null, cadastro),
            // Finalizado em novembro (não conta nos finalizados de dezembro)
            Finalizado("D", TipoCard.Correcao, Fuso.Local(2026, 11, 1), Fuso.Local(2026, 11, 30, 23, 0), Cenario.TransportesSilva),
            // Em andamento
            Card.Criar("E", TipoCard.NovoDesenvolvimento, Etapa.EmEspera, Cenario.Dono, Fuso.Local(2026, 12, 12)),
            Card.Criar("F", TipoCard.Correcao, Etapa.EmHomologacao, Cenario.Dono, Fuso.Local(2026, 10, 1)),
        };
        var excluido = Finalizado("G", TipoCard.Correcao, Fuso.Local(2026, 12, 1), Fuso.Local(2026, 12, 2));
        excluido.IsDeleted = true;
        cards.Add(excluido);

        var a = AnaliseCalculator.Calcular(cards, 2026, 12, Cenario.Agora, Fuso.Brasilia);

        Assert.Equal(3, a.Finalizados);
        Assert.Equal(2, a.ChamadosFinalizados);
        Assert.Equal(1, a.NovosDesenvolvimentos);
        Assert.Equal(2, a.Correcoes);
        Assert.Equal(3, a.CriadosNoMes); // A, C, E
        Assert.Equal(5.0, a.MediaDiasInicioAoFim); // (4 + 10 + 1) / 3
        Assert.Equal([new("WR.Cadastro", 2), new("WR.Frota", 2)], a.FinalizadosPorModulo);
        Assert.Equal([new("LogBR", 2)], a.ChamadosPorEmpresa);
        Assert.Equal(
            [new("Em Espera", 1), new("Em Desenvolvimento", 0), new("Em Homologação", 1), new("Finalizados (todos)", 4)],
            a.CardsPorEtapa);
    }

    [Fact]
    public void Mes_sem_finalizados_nao_tem_media()
    {
        var a = AnaliseCalculator.Calcular([], 2026, 12, Cenario.Agora, Fuso.Brasilia);

        Assert.Equal(0, a.Finalizados);
        Assert.Null(a.MediaDiasInicioAoFim);
        Assert.Empty(a.FinalizadosPorModulo);
    }
}
