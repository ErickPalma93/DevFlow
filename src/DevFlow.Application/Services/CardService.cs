using DevFlow.Application.Abstractions;
using DevFlow.Application.Calculos;
using DevFlow.Application.Dtos;
using DevFlow.Domain.Entities;
using DevFlow.Domain.Enums;
using DevFlow.Domain.Rules;

namespace DevFlow.Application.Services;

public sealed class CardService(
    ICardRepository cards,
    ICatalogoRepository catalogo,
    IClock clock,
    ICurrentUserService usuario) : ICardService
{
    public async Task<QuadroDto> ObterQuadroAsync(string? busca, int anoFinalizados, int mesFinalizados, CancellationToken ct = default)
    {
        var todos = await cards.ListarAsync(ct);
        var agora = clock.UtcNow;
        var fuso = clock.Fuso;
        var mes = Periodo.Mes(anoFinalizados, mesFinalizados);

        var filtrados = todos.Where(c => CardBusca.Corresponde(c, busca)).ToList();

        var colunas = EtapaExtensions.Todas.Select(etapa =>
        {
            var daEtapa = filtrados.Where(c => c.Etapa == etapa);
            daEtapa = etapa == Etapa.Finalizados
                ? daEtapa.Where(c => mes.Contem(c.FinishedAt, fuso)).OrderByDescending(c => c.FinishedAt)
                : daEtapa.OrderBy(c => c.EntrouNaEtapaAtualEm());
            return new ColunaDto(etapa, daEtapa.Select(c => CardMapper.ParaResumo(c, agora, fuso)).ToList());
        }).ToList();

        var meses = Meses.Listar(
            clock.HojeLocal(),
            todos.Where(c => c.FinishedAt.HasValue).Select(c => Datas.DiaLocal(c.FinishedAt!.Value, fuso)));

        return new QuadroDto(colunas, meses);
    }

    public async Task<CardDetalheDto?> ObterAsync(Guid id, CancellationToken ct = default)
    {
        var card = await cards.ObterAsync(id, ct);
        return card is null ? null : CardMapper.ParaDetalhe(card, clock.UtcNow, clock.Fuso);
    }

    public async Task<Guid> SalvarAsync(CardFormDto form, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(form.Titulo))
            throw new ArgumentException("O título é obrigatório.");

        Guid? empresaId = null;
        if (form.TeveChamado && !string.IsNullOrWhiteSpace(form.EmpresaNome))
            empresaId = (await catalogo.ObterOuCriarEmpresaAsync(form.EmpresaNome, ct)).Id;

        var agora = clock.UtcNow;

        if (form.Id is null)
        {
            var novo = Card.Criar(form.Titulo, form.Tipo, form.Etapa, usuario.UserId, agora);
            Aplicar(novo, form, empresaId, agora);
            await cards.AdicionarAsync(novo, ct);
            return novo.Id;
        }

        var achou = await cards.AlterarAsync(form.Id.Value, card => Aplicar(card, form, empresaId, agora), ct);
        if (!achou)
            throw new InvalidOperationException("Card não encontrado. Ele pode ter sido excluído.");
        return form.Id.Value;
    }

    public async Task MoverAsync(Guid id, Etapa novaEtapa, CancellationToken ct = default)
    {
        var agora = clock.UtcNow;
        await cards.AlterarAsync(id, card => card.MoverPara(novaEtapa, agora), ct);
    }

    public Task ExcluirAsync(Guid id, CancellationToken ct = default) =>
        cards.AlterarAsync(id, card => card.IsDeleted = true, ct);

    /// <summary>Copia o formulário para a entidade (campos, etapa, módulos e PRs).</summary>
    private static void Aplicar(Card card, CardFormDto form, Guid? empresaId, DateTime agora)
    {
        card.Titulo = form.Titulo.Trim();
        card.Descricao = Limpar(form.Descricao);
        card.Observacao = Limpar(form.Observacao);
        card.Tipo = form.Tipo;
        card.TeveChamado = form.TeveChamado;
        card.NumeroChamado = form.TeveChamado ? Limpar(form.NumeroChamado)?.TrimStart('#') : null;
        card.EmpresaId = form.TeveChamado ? empresaId : null;
        card.MoverPara(form.Etapa, agora);

        // Módulos: remove (soft delete) os desmarcados e adiciona os novos.
        var desejados = form.ModuloIds.Distinct().ToHashSet();
        foreach (var ligacao in card.Modulos.Where(m => !m.IsDeleted))
        {
            if (!desejados.Remove(ligacao.ModuloId))
                ligacao.IsDeleted = true;
        }
        foreach (var moduloId in desejados)
            card.Modulos.Add(new CardModulo { CardId = card.Id, ModuloId = moduloId });

        // PRs: remove os que saíram, atualiza os que ficaram e adiciona os novos.
        var prsDoForm = form.PullRequests.Where(p => !string.IsNullOrWhiteSpace(p.Valor)).ToList();
        foreach (var pr in card.PullRequests.Where(p => !p.IsDeleted))
        {
            var noForm = prsDoForm.FirstOrDefault(p => p.Id == pr.Id);
            if (noForm is null)
            {
                pr.IsDeleted = true;
                continue;
            }
            pr.Valor = noForm.Valor.Trim();
            pr.Rotulo = Limpar(noForm.Rotulo);
        }
        // CreatedAt + i milissegundos: os PRs novos mantêm a ordem em que foram adicionados.
        var novos = prsDoForm.Where(p => p.Id is null || card.PullRequests.All(x => x.Id != p.Id)).ToList();
        for (var i = 0; i < novos.Count; i++)
        {
            card.PullRequests.Add(new PullRequest
            {
                CardId = card.Id,
                Valor = novos[i].Valor.Trim(),
                Rotulo = Limpar(novos[i].Rotulo),
                CreatedAt = agora.AddMilliseconds(i),
            });
        }
    }

    private static string? Limpar(string? texto) => string.IsNullOrWhiteSpace(texto) ? null : texto.Trim();
}
