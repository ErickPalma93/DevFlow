using System.Text;
using DevFlow.Application.Dtos;
using DevFlow.Domain.Entities;
using DevFlow.Domain.Enums;
using DevFlow.Domain.Rules;

namespace DevFlow.Application.Calculos;

/// <summary>Monta o relatório .txt de um dia, semana ou mês.</summary>
public static class RelatorioBuilder
{
    private const int Largura = 60;
    private const int LarguraRotulo = 24;
    private static readonly string LinhaDupla = new('=', Largura);
    private static readonly string LinhaSimples = new('-', Largura);

    public static RelatorioDto Gerar(IReadOnlyCollection<Card> cards, Periodo periodo, DateTime agoraUtc, TimeZoneInfo fuso)
    {
        var ativos = cards.Where(c => !c.IsDeleted).ToList();

        var finalizados = ativos
            .Where(c => c.Etapa == Etapa.Finalizados && periodo.Contem(c.FinishedAt, fuso))
            .OrderBy(c => c.FinishedAt)
            .ToList();

        var criados = ativos
            .Where(c => periodo.Contem(c.CreatedAt, fuso))
            .OrderBy(c => c.CreatedAt)
            .ToList();

        var movimentacoes = Movimentacoes(ativos)
            .Where(m => periodo.Contem(m.Quando, fuso))
            .OrderBy(m => m.Quando)
            .ToList();

        var sb = new StringBuilder();
        Linha(sb, "DEVFLOW — RELATÓRIO DE ATIVIDADES");
        Linha(sb, $"PERÍODO: {periodo.Descricao()}");
        Linha(sb, $"Gerado em {Datas.FormatarDataHora(agoraUtc, fuso)}");
        Linha(sb, LinhaDupla);
        Linha(sb);

        Linha(sb, "RESUMO");
        Resumo(sb, "Finalizados", finalizados.Count);
        Resumo(sb, "Novos desenvolvimentos", finalizados.Count(c => c.Tipo == TipoCard.NovoDesenvolvimento));
        Resumo(sb, "Correções", finalizados.Count(c => c.Tipo == TipoCard.Correcao));
        Resumo(sb, "Chamados finalizados", finalizados.Count(c => c.TeveChamado));
        Resumo(sb, "Cards criados", criados.Count);
        Resumo(sb, "Movimentações", movimentacoes.Count);

        Secao(sb, "FINALIZADOS NO PERÍODO");
        if (finalizados.Count == 0)
            Linha(sb, "  (nenhum)");
        foreach (var c in finalizados)
            Finalizado(sb, c, agoraUtc, fuso);

        Secao(sb, "MOVIMENTAÇÕES");
        if (movimentacoes.Count == 0)
            Linha(sb, "  (nenhuma)");
        foreach (var m in movimentacoes)
            Linha(sb, $"{Datas.FormatarDataHora(m.Quando, fuso)}  {m.Card.Titulo}: {m.De.Nome()} → {m.Para.Nome()}");

        Secao(sb, "CRIADOS NO PERÍODO");
        if (criados.Count == 0)
            Linha(sb, "  (nenhum)");
        foreach (var c in criados)
            Linha(sb, $"- {Datas.FormatarDataHora(c.CreatedAt, fuso)}  {c.Titulo} ({c.Etapa.Nome()})");

        Secao(sb, "EM ANDAMENTO AGORA");
        foreach (var etapa in EtapaExtensions.EmAndamento)
        {
            var naEtapa = ativos
                .Where(c => c.Etapa == etapa)
                .OrderBy(c => c.EntrouNaEtapaAtualEm())
                .ToList();
            Linha(sb, $"{etapa.Nome().ToUpperInvariant()} ({naEtapa.Count})");
            if (naEtapa.Count == 0)
                Linha(sb, "  (vazio)");
            foreach (var c in naEtapa)
                Linha(sb, EmAndamento(c, agoraUtc, fuso));
        }

        return new RelatorioDto(sb.ToString(), NomeArquivo(periodo));
    }

    public static string NomeArquivo(Periodo periodo) => periodo.Tipo switch
    {
        TipoPeriodo.Dia => $"devflow-dia-{periodo.Inicio:yyyy-MM-dd}.txt",
        TipoPeriodo.Semana => $"devflow-semana-{periodo.Inicio:yyyy-MM-dd}.txt",
        _ => $"devflow-mes-{periodo.Inicio:yyyy-MM}.txt",
    };

    private sealed record Movimentacao(Card Card, Etapa De, Etapa Para, DateTime Quando);

    /// <summary>Mudanças de etapa. A entrada inicial (criação) não conta como movimentação.</summary>
    private static IEnumerable<Movimentacao> Movimentacoes(IEnumerable<Card> cards)
    {
        foreach (var card in cards)
        {
            var h = card.HistoricoOrdenado();
            for (var i = 1; i < h.Count; i++)
                yield return new Movimentacao(card, h[i - 1].Etapa, h[i].Etapa, h[i].EntrouEm);
        }
    }

    private static void Finalizado(StringBuilder sb, Card c, DateTime agoraUtc, TimeZoneInfo fuso)
    {
        Linha(sb, $"- [{c.Tipo.Nome()}] {c.Titulo}");

        var modulos = CardMapper.NomesModulos(c);
        if (modulos.Count > 0)
            Linha(sb, $"    Módulos: {string.Join(", ", modulos)}");

        var chamado = CardTextos.Chamado(c.TeveChamado, c.NumeroChamado, c.Empresa?.Nome, " — ");
        if (chamado is not null)
            Linha(sb, $"    Chamado: {chamado}");

        var prs = CardMapper.PullRequestsAtivos(c);
        if (prs.Count > 0)
            Linha(sb, $"    PRs: {string.Join(", ", prs.Select(p => p.Texto))}");

        if (!string.IsNullOrWhiteSpace(c.Descricao))
            Linha(sb, $"    Descrição: {Indentar(c.Descricao)}");
        if (!string.IsNullOrWhiteSpace(c.Observacao))
            Linha(sb, $"    Obs.: {Indentar(c.Observacao)}");

        var dias = TempoCalculator.DiasTotal(c, agoraUtc, fuso);
        var duracao = dias <= 0 ? "no mesmo dia" : $"{TempoCalculator.FormatarQuantidadeDias(dias)} do início ao fim";
        Linha(sb, $"    Finalizado em {Datas.FormatarDataHora(c.FinishedAt!.Value, fuso)} — {duracao}");
    }

    private static string EmAndamento(Card c, DateTime agoraUtc, TimeZoneInfo fuso)
    {
        var dias = TempoCalculator.DiasNaEtapaAtual(c, agoraUtc, fuso);
        var texto = $"- {c.Titulo} — {(dias <= 0 ? "entrou hoje nesta etapa" : $"{TempoCalculator.FormatarDias(dias)} nesta etapa")}";

        if (c.TeveChamado)
        {
            var temNumero = !string.IsNullOrWhiteSpace(c.NumeroChamado);
            var temEmpresa = !string.IsNullOrWhiteSpace(c.Empresa?.Nome);
            texto += " — chamado";
            if (temNumero) texto += " " + CardTextos.NumeroChamado(c.NumeroChamado!);
            if (temEmpresa) texto += $" ({c.Empresa!.Nome})";
        }

        return texto;
    }

    private static void Resumo(StringBuilder sb, string rotulo, int valor)
    {
        var pontos = Math.Max(1, LarguraRotulo - rotulo.Length - 1);
        Linha(sb, $"  {rotulo} {new string('.', pontos)} {valor}");
    }

    private static void Secao(StringBuilder sb, string titulo)
    {
        Linha(sb);
        Linha(sb, LinhaSimples);
        Linha(sb, titulo);
        Linha(sb, LinhaSimples);
    }

    /// <summary>Textos com várias linhas continuam alinhados.</summary>
    private static string Indentar(string texto) =>
        string.Join("\r\n      ", texto.Trim().Split(["\r\n", "\n"], StringSplitOptions.None));

    // Sempre CRLF: o .txt abre bonito no Bloco de Notas.
    private static void Linha(StringBuilder sb, string texto = "") => sb.Append(texto).Append("\r\n");
}
