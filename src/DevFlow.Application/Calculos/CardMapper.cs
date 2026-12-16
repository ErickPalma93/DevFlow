using DevFlow.Application.Dtos;
using DevFlow.Domain.Entities;
using DevFlow.Domain.Enums;
using DevFlow.Domain.Rules;

namespace DevFlow.Application.Calculos;

public static class CardMapper
{
    public static IReadOnlyList<string> NomesModulos(Card card) =>
        card.Modulos
            .Where(m => !m.IsDeleted && m.Modulo is not null)
            .OrderBy(m => m.Modulo!.Ordem)
            .ThenBy(m => m.Modulo!.Nome)
            .Select(m => m.Modulo!.Nome)
            .ToList();

    public static IReadOnlyList<PullRequest> PullRequestsAtivos(Card card) =>
        card.PullRequests.Where(p => !p.IsDeleted).OrderBy(p => p.CreatedAt).ToList();

    public static CardResumoDto ParaResumo(Card card, DateTime agoraUtc, TimeZoneInfo fuso) => new(
        card.Id,
        card.Titulo,
        card.Tipo,
        card.Etapa,
        card.TeveChamado,
        card.NumeroChamado,
        card.Empresa?.Nome,
        NomesModulos(card),
        TempoCalculator.DiasNaEtapaAtual(card, agoraUtc, fuso),
        TempoCalculator.EstaParado(card, agoraUtc, fuso),
        card.FinishedAt is { } f ? Datas.ParaLocal(f, fuso) : null,
        TempoCalculator.DiasTotal(card, agoraUtc, fuso));

    public static CardFormDto ParaForm(Card card) => new()
    {
        Id = card.Id,
        Titulo = card.Titulo,
        Descricao = card.Descricao,
        Observacao = card.Observacao,
        Etapa = card.Etapa,
        Tipo = card.Tipo,
        TeveChamado = card.TeveChamado,
        NumeroChamado = card.NumeroChamado,
        EmpresaNome = card.Empresa?.Nome,
        ModuloIds = card.Modulos.Where(m => !m.IsDeleted).Select(m => m.ModuloId).Distinct().ToList(),
        PullRequests = PullRequestsAtivos(card)
            .Select(p => new PullRequestFormDto { Id = p.Id, Valor = p.Valor, Rotulo = p.Rotulo })
            .ToList(),
    };

    public static CardDetalheDto ParaDetalhe(Card card, DateTime agoraUtc, TimeZoneInfo fuso)
    {
        var tempos = TempoCalculator.TempoPorEtapa(card, agoraUtc);
        var historico = card.HistoricoOrdenado();

        return new CardDetalheDto(
            ParaForm(card),
            Datas.ParaLocal(card.CreatedAt, fuso),
            card.FinishedAt is { } f ? Datas.ParaLocal(f, fuso) : null,
            TempoCalculator.DiasNaEtapaAtual(card, agoraUtc, fuso),
            EtapaExtensions.EmAndamento
                .Select(e => new TempoEtapaDto(e.NomeCurto(), TempoCalculator.FormatarDuracao(tempos[e])))
                .ToList(),
            TempoCalculator.FormatarDuracao(TempoCalculator.TempoTotal(card, agoraUtc)),
            historico
                .Select((h, i) => new HistoricoDto(h.Etapa, i == 0 ? null : historico[i - 1].Etapa, Datas.ParaLocal(h.EntrouEm, fuso)))
                .Reverse()
                .ToList());
    }
}
