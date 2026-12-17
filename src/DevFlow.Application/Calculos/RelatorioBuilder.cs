using System.Text;
using DevFlow.Application.Dtos;
using DevFlow.Domain.Entities;
using DevFlow.Domain.Enums;
using DevFlow.Domain.Rules;

namespace DevFlow.Application.Calculos;

/// <summary>
/// Relatório .txt simples de um mês: quantos foram finalizados no mês,
/// quantos estão em cada etapa agora e os nomes dos cards de cada situação.
/// </summary>
public static class RelatorioBuilder
{
    private const int Largura = 60;
    private const int LarguraRotulo = 24;
    private static readonly string LinhaDupla = new('=', Largura);
    private static readonly string LinhaSimples = new('-', Largura);

    public static RelatorioDto Gerar(IReadOnlyCollection<Card> cards, int ano, int mes, DateTime agoraUtc, TimeZoneInfo fuso)
    {
        var ativos = cards.Where(c => !c.IsDeleted).ToList();

        var finalizados = AnaliseCalculator.FinalizadosNoMes(ativos, ano, mes, fuso)
            .OrderBy(c => c.FinishedAt)
            .ToList();
        var emDesenvolvimento = NaEtapa(ativos, Etapa.EmDesenvolvimento);
        var emHomologacao = NaEtapa(ativos, Etapa.EmHomologacao);
        var emEspera = NaEtapa(ativos, Etapa.EmEspera);

        var sb = new StringBuilder();
        Linha(sb, $"DEVFLOW — RELATÓRIO DE {Datas.NomeMesAno(ano, mes).ToUpperInvariant()}");
        Linha(sb, $"Gerado em {Datas.FormatarDataHora(agoraUtc, fuso)}");
        Linha(sb, LinhaDupla);
        Linha(sb);

        Linha(sb, "RESUMO");
        Resumo(sb, "Finalizados no mês", finalizados.Count);
        Resumo(sb, "Em desenvolvimento", emDesenvolvimento.Count);
        Resumo(sb, "Em homologação", emHomologacao.Count);
        Resumo(sb, "Em espera", emEspera.Count);

        Secao(sb, "FINALIZADOS NO MÊS", finalizados.Select(c => c.Titulo));
        Secao(sb, "EM DESENVOLVIMENTO", emDesenvolvimento.Select(c => c.Atual ? $"{c.Titulo} (atual)" : c.Titulo));
        Secao(sb, "EM HOMOLOGAÇÃO", emHomologacao.Select(c => c.Titulo));
        Secao(sb, "EM ESPERA", emEspera.Select(c => c.Titulo));

        return new RelatorioDto(sb.ToString(), NomeArquivo(ano, mes));
    }

    public static string NomeArquivo(int ano, int mes) => $"devflow-relatorio-{ano:0000}-{mes:00}.txt";

    /// <summary>Cards da etapa, o atual primeiro e depois os mais antigos na etapa.</summary>
    private static List<Card> NaEtapa(IEnumerable<Card> cards, Etapa etapa) =>
        cards.Where(c => c.Etapa == etapa)
            .OrderByDescending(c => c.Atual)
            .ThenBy(c => c.EntrouNaEtapaAtualEm())
            .ToList();

    private static void Resumo(StringBuilder sb, string rotulo, int valor)
    {
        var pontos = Math.Max(1, LarguraRotulo - rotulo.Length - 1);
        Linha(sb, $"  {rotulo} {new string('.', pontos)} {valor}");
    }

    private static void Secao(StringBuilder sb, string titulo, IEnumerable<string> nomes)
    {
        var lista = nomes.ToList();
        Linha(sb);
        Linha(sb, LinhaSimples);
        Linha(sb, $"{titulo} ({lista.Count})");
        Linha(sb, LinhaSimples);
        if (lista.Count == 0)
            Linha(sb, "  (nenhum)");
        foreach (var nome in lista)
            Linha(sb, $"- {nome}");
    }

    // Sempre CRLF: o .txt abre bonito no Bloco de Notas.
    private static void Linha(StringBuilder sb, string texto = "") => sb.Append(texto).Append("\r\n");
}
