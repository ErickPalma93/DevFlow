using DevFlow.Application.Calculos;
using DevFlow.Domain.Entities;
using DevFlow.Domain.Enums;
using DevFlow.Tests.Support;

namespace DevFlow.Tests.Application;

public class RelatorioBuilderTests
{
    [Fact]
    public void Relatorio_do_mes_no_formato_simples()
    {
        var cards = Cenario.Todos();
        cards.Single(c => c.Etapa == Etapa.EmDesenvolvimento).Atual = true;

        var r = RelatorioBuilder.Gerar(cards, 2026, 12, Cenario.Agora, Fuso.Brasilia);

        var esperado = string.Join("\r\n",
            "DEVFLOW — RELATÓRIO DE DEZEMBRO DE 2026",
            "Gerado em 16/12/2026 17:10",
            "============================================================",
            "",
            "RESUMO",
            "  Finalizados no mês ..... 1",
            "  Em desenvolvimento ..... 1",
            "  Em homologação ......... 0",
            "  Em espera .............. 1",
            "",
            "------------------------------------------------------------",
            "FINALIZADOS NO MÊS (1)",
            "------------------------------------------------------------",
            "- Corrigir rateio de frota",
            "",
            "------------------------------------------------------------",
            "EM DESENVOLVIMENTO (1)",
            "------------------------------------------------------------",
            "- Ajustar cálculo de ICMS no CT-e (atual)",
            "",
            "------------------------------------------------------------",
            "EM HOMOLOGAÇÃO (0)",
            "------------------------------------------------------------",
            "  (nenhum)",
            "",
            "------------------------------------------------------------",
            "EM ESPERA (1)",
            "------------------------------------------------------------",
            "- Nova tela de motoristas",
            "");

        Assert.Equal(esperado, r.Texto);
        Assert.Equal("devflow-relatorio-2026-12.txt", r.NomeArquivo);
    }

    [Fact]
    public void Finalizados_sao_so_os_do_mes_escolhido()
    {
        var r = RelatorioBuilder.Gerar(Cenario.Todos(), 2026, 11, Cenario.Agora, Fuso.Brasilia);

        Assert.StartsWith("DEVFLOW — RELATÓRIO DE NOVEMBRO DE 2026\r\n", r.Texto);
        Assert.Contains("  Finalizados no mês ..... 0", r.Texto);
        Assert.Contains("FINALIZADOS NO MÊS (0)\r\n------------------------------------------------------------\r\n  (nenhum)", r.Texto);
        // As etapas em andamento são sempre "agora".
        Assert.Contains("  Em desenvolvimento ..... 1", r.Texto);
        Assert.DoesNotContain("(atual)", r.Texto);
        Assert.Equal("devflow-relatorio-2026-11.txt", r.NomeArquivo);
    }

    [Fact]
    public void Cards_excluidos_nao_aparecem()
    {
        var cards = Cenario.Todos();
        foreach (var c in cards) c.IsDeleted = true;

        var r = RelatorioBuilder.Gerar(cards, 2026, 12, Cenario.Agora, Fuso.Brasilia);

        Assert.DoesNotContain("- ", r.Texto.Replace("DEVFLOW — ", ""));
        Assert.Contains("  Em espera .............. 0", r.Texto);
    }

    [Fact]
    public void Atual_vem_primeiro_e_os_outros_pela_ordem_de_chegada()
    {
        var antigo = Card.Criar("Antigo", TipoCard.Correcao, Etapa.EmDesenvolvimento, Cenario.Dono, Fuso.Local(2026, 12, 1));
        var novo = Card.Criar("Novo", TipoCard.Correcao, Etapa.EmDesenvolvimento, Cenario.Dono, Fuso.Local(2026, 12, 10));
        novo.Atual = true;

        var r = RelatorioBuilder.Gerar([antigo, novo], 2026, 12, Cenario.Agora, Fuso.Brasilia);

        Assert.Contains("EM DESENVOLVIMENTO (2)\r\n------------------------------------------------------------\r\n- Novo (atual)\r\n- Antigo\r\n", r.Texto);
    }
}
