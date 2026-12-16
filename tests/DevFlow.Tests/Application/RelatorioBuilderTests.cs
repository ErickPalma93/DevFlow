using DevFlow.Application.Calculos;
using DevFlow.Domain.Entities;
using DevFlow.Domain.Enums;
using DevFlow.Domain.Rules;
using DevFlow.Tests.Support;

namespace DevFlow.Tests.Application;

public class RelatorioBuilderTests
{
    [Fact]
    public void Relatorio_da_semana_no_formato_combinado()
    {
        var relatorio = RelatorioBuilder.Gerar(
            Cenario.Todos(), Periodo.Semana(new DateOnly(2026, 12, 16)), Cenario.Agora, Fuso.Brasilia);

        var esperado = """
            DEVFLOW — RELATÓRIO DE ATIVIDADES
            PERÍODO: SEMANA DE 14/12/2026 A 20/12/2026
            Gerado em 16/12/2026 17:10
            ============================================================

            RESUMO
              Finalizados ............ 1
              Novos desenvolvimentos . 0
              Correções .............. 1
              Chamados finalizados ... 1
              Cards criados .......... 1
              Movimentações .......... 1

            ------------------------------------------------------------
            FINALIZADOS NO PERÍODO
            ------------------------------------------------------------
            - [Correção] Corrigir rateio de frota
                Módulos: WR.Frota
                Chamado: #47001 — LogBR
                PRs: #1100
                Descrição: ...
                Obs.: ...
                Finalizado em 15/12/2026 17:10 — 5 dias do início ao fim

            ------------------------------------------------------------
            MOVIMENTAÇÕES
            ------------------------------------------------------------
            15/12/2026 17:10  Corrigir rateio de frota: Em Homologação → Finalizados

            ------------------------------------------------------------
            CRIADOS NO PERÍODO
            ------------------------------------------------------------
            - 14/12/2026 17:10  Nova tela de motoristas (Em Espera)

            ------------------------------------------------------------
            EM ANDAMENTO AGORA
            ------------------------------------------------------------
            EM ESPERA (1)
            - Nova tela de motoristas — 2 dias nesta etapa
            EM DESENVOLVIMENTO (1)
            - Ajustar cálculo de ICMS no CT-e — 8 dias nesta etapa — chamado #48213 (Transportes Silva)
            EM HOMOLOGAÇÃO (0)
              (vazio)

            """.ReplaceLineEndings("\r\n");

        Assert.Equal(esperado, relatorio.Texto);
        Assert.Equal("devflow-semana-2026-12-14.txt", relatorio.NomeArquivo);
    }

    [Fact]
    public void Relatorio_do_dia_mostra_so_o_que_aconteceu_no_dia()
    {
        var relatorio = RelatorioBuilder.Gerar(
            Cenario.Todos(), Periodo.Dia(new DateOnly(2026, 12, 14)), Cenario.Agora, Fuso.Brasilia);

        Assert.Contains("PERÍODO: DIA 14/12/2026", relatorio.Texto);
        Assert.Contains("  Finalizados ............ 0", relatorio.Texto);
        Assert.Contains("  Cards criados .......... 1", relatorio.Texto);
        Assert.Contains("  Movimentações .......... 0", relatorio.Texto);
        Assert.Contains("FINALIZADOS NO PERÍODO\r\n------------------------------------------------------------\r\n  (nenhum)", relatorio.Texto);
        Assert.Equal("devflow-dia-2026-12-14.txt", relatorio.NomeArquivo);
    }

    [Fact]
    public void Relatorio_do_mes_conta_tudo_de_dezembro()
    {
        var relatorio = RelatorioBuilder.Gerar(
            Cenario.Todos(), Periodo.Mes(2026, 12), Cenario.Agora, Fuso.Brasilia);

        Assert.Contains("PERÍODO: MÊS DE DEZEMBRO DE 2026 (01/12/2026 A 31/12/2026)", relatorio.Texto);
        Assert.Contains("  Cards criados .......... 3", relatorio.Texto);
        Assert.Equal("devflow-mes-2026-12.txt", relatorio.NomeArquivo);
    }

    [Fact]
    public void Cards_excluidos_nao_aparecem()
    {
        var cards = Cenario.Todos();
        foreach (var c in cards) c.IsDeleted = true;

        var relatorio = RelatorioBuilder.Gerar(cards, Periodo.Mes(2026, 12), Cenario.Agora, Fuso.Brasilia);

        Assert.Contains("  Cards criados .......... 0", relatorio.Texto);
        Assert.DoesNotContain("rateio", relatorio.Texto);
    }

    [Fact]
    public void Descricao_com_varias_linhas_fica_alinhada()
    {
        var card = Cenario.RateioFrota();
        card.Descricao = "linha 1\nlinha 2";

        var texto = RelatorioBuilder.Gerar([card], Periodo.Mes(2026, 12), Cenario.Agora, Fuso.Brasilia).Texto;

        Assert.Contains("    Descrição: linha 1\r\n      linha 2\r\n", texto);
    }

    [Fact]
    public void Pr_com_rotulo_e_url()
    {
        var card = Card.Criar("X", TipoCard.Correcao, Etapa.EmEspera, Cenario.Dono, Fuso.Local(2026, 12, 15));
        card.PullRequests.Add(new PullRequest { Valor = "https://git/pr/9", Rotulo = "API" });
        card.MoverPara(Etapa.Finalizados, Fuso.Local(2026, 12, 15, 18, 0));

        var texto = RelatorioBuilder.Gerar([card], Periodo.Dia(new DateOnly(2026, 12, 15)), Cenario.Agora, Fuso.Brasilia).Texto;

        Assert.Contains("    PRs: API (https://git/pr/9)", texto);
        Assert.Contains("— no mesmo dia", texto);
    }
}
