using DevFlow.Application.Dtos;
using DevFlow.Domain.Entities;
using DevFlow.Domain.Enums;
using DevFlow.Domain.Rules;

namespace DevFlow.Application.Calculos;

public static class CardMapper
{
    public static IReadOnlyList<string> NomesProjetos(Card card) =>
        card.Projetos
            .Where(m => !m.IsDeleted && m.Projeto is not null)
            .OrderBy(m => m.Projeto!.Ordem)
            .ThenBy(m => m.Projeto!.Nome)
            .Select(m => m.Projeto!.Nome)
            .ToList();

    public static IReadOnlyList<PullRequest> PullRequestsAtivos(Card card) =>
        card.PullRequests.Where(p => !p.IsDeleted).OrderBy(p => p.CreatedAt).ToList();

    public static CardResumoDto ParaResumo(Card card, DateTime agoraUtc, TimeZoneInfo fuso) => new(
        card.Id,
        card.Titulo,
        card.Descricao,
        card.Observacao,
        card.Tipo,
        card.Etapa,
        card.Etapa == Etapa.EmDesenvolvimento && card.Atual,
        card.Origem,
        CardTextos.Origem(card),
        NomesProjetos(card),
        PullRequestsAtivos(card).Select(p => new PrResumoDto(p.TextoCurto, p.EhUrl ? p.Valor.Trim() : null)).ToList(),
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
        Origem = card.Origem,
        NumeroChamado = card.NumeroChamado,
        SolicitanteNome = card.SolicitanteNome,
        SolicitanteEmail = card.SolicitanteEmail,
        EmpresaNome = card.Empresa?.Nome,
        Atual = card.Etapa == Etapa.EmDesenvolvimento ? card.Atual : null,
        ProjetoIds = card.Projetos.Where(m => !m.IsDeleted).Select(m => m.ProjetoId).Distinct().ToList(),
        PullRequests = PullRequestsAtivos(card)
            .Select(p => new PullRequestFormDto { Id = p.Id, Valor = p.Valor, Rotulo = p.Rotulo })
            .ToList(),
    };

    public static CardDetalheDto ParaDetalhe(Card card, DateTime agoraUtc, TimeZoneInfo fuso)
    {
        var tempos = TempoCalculator.TempoPorEtapa(card, agoraUtc);

        return new CardDetalheDto(
            ParaForm(card),
            Datas.ParaLocal(card.CreatedAt, fuso),
            card.FinishedAt is { } f ? Datas.ParaLocal(f, fuso) : null,
            TempoCalculator.DiasNaEtapaAtual(card, agoraUtc, fuso),
            EtapaExtensions.EmAndamento
                .Select(e => new TempoEtapaDto(e.NomeCurto(), TempoCalculator.FormatarDuracao(tempos[e])))
                .ToList(),
            TempoCalculator.FormatarDuracao(TempoCalculator.TempoTotal(card, agoraUtc)));
    }
}
