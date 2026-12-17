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
        if (form.Origem.UsaEmpresa() && !string.IsNullOrWhiteSpace(form.EmpresaNome))
            empresaId = (await catalogo.ObterOuCriarEmpresaAsync(form.EmpresaNome, ct)).Id;

        var agora = clock.UtcNow;
        var haOutroAtual = await HaOutroAtualAsync(form.Id, ct);
        var ficaAtual = form.Etapa == Etapa.EmDesenvolvimento && (form.Atual ?? !haOutroAtual);

        Guid id;
        if (form.Id is null)
        {
            var novo = Card.Criar(form.Titulo, form.Tipo, form.Etapa, usuario.UserId, agora);
            Aplicar(novo, form, empresaId, ficaAtual, agora);
            await cards.AdicionarAsync(novo, ct);
            id = novo.Id;
        }
        else
        {
            var achou = await cards.AlterarAsync(form.Id.Value, card => Aplicar(card, form, empresaId, ficaAtual, agora), ct);
            if (!achou)
                throw new InvalidOperationException("Card não encontrado. Ele pode ter sido excluído.");
            id = form.Id.Value;
        }

        if (ficaAtual)
            await PausarOutrosAsync(id, ct);
        return id;
    }

    public async Task MoverAsync(Guid id, Etapa novaEtapa, CancellationToken ct = default)
    {
        var agora = clock.UtcNow;
        var haOutroAtual = await HaOutroAtualAsync(id, ct);
        await cards.AlterarAsync(id, card =>
        {
            // Quem chega em Desenvolvimento vira o atual se não houver outro.
            if (card.MoverPara(novaEtapa, agora) && novaEtapa == Etapa.EmDesenvolvimento)
                card.Atual = !haOutroAtual;
        }, ct);
    }

    public async Task DefinirAtualAsync(Guid id, bool atual, CancellationToken ct = default)
    {
        var mudou = false;
        await cards.AlterarAsync(id, card =>
        {
            if (card.Etapa != Etapa.EmDesenvolvimento) return;
            card.Atual = atual;
            mudou = true;
        }, ct);

        if (mudou && atual)
            await PausarOutrosAsync(id, ct);
    }

    public Task ExcluirAsync(Guid id, CancellationToken ct = default) =>
        cards.AlterarAsync(id, card => card.IsDeleted = true, ct);

    /// <summary>Existe outro card (diferente deste) marcado como atual em Desenvolvimento?</summary>
    private async Task<bool> HaOutroAtualAsync(Guid? id, CancellationToken ct) =>
        (await cards.ListarAsync(ct)).Any(c => c.Id != id && c.Etapa == Etapa.EmDesenvolvimento && c.Atual);

    /// <summary>Só um card é o atual: os outros ficam pausados.</summary>
    private async Task PausarOutrosAsync(Guid atualId, CancellationToken ct)
    {
        var outros = (await cards.ListarAsync(ct)).Where(c => c.Id != atualId && c.Atual).Select(c => c.Id).ToList();
        foreach (var outro in outros)
            await cards.AlterarAsync(outro, c => c.Atual = false, ct);
    }

    /// <summary>Copia o formulário para a entidade (campos, origem, etapa, projetos e PRs).</summary>
    private static void Aplicar(Card card, CardFormDto form, Guid? empresaId, bool atual, DateTime agora)
    {
        card.Titulo = form.Titulo.Trim();
        card.Descricao = Limpar(form.Descricao);
        card.Observacao = Limpar(form.Observacao);
        card.Tipo = form.Tipo;

        // Origem: guarda só os campos que fazem sentido para ela.
        card.Origem = form.Origem;
        card.NumeroChamado = form.Origem == OrigemCard.Chamado ? Limpar(form.NumeroChamado)?.TrimStart('#') : null;
        card.SolicitanteNome = form.Origem == OrigemCard.Teams ? Limpar(form.SolicitanteNome) : null;
        card.SolicitanteEmail = form.Origem == OrigemCard.Email ? Limpar(form.SolicitanteEmail) : null;
        card.EmpresaId = form.Origem.UsaEmpresa() ? empresaId : null;
        if (card.EmpresaId is null)
            card.Empresa = null;

        card.MoverPara(form.Etapa, agora);
        card.Atual = atual;

        // Projetos: remove (soft delete) os desmarcados e adiciona os novos.
        var desejados = form.ProjetoIds.Distinct().ToHashSet();
        foreach (var ligacao in card.Projetos.Where(m => !m.IsDeleted))
        {
            if (!desejados.Remove(ligacao.ProjetoId))
                ligacao.IsDeleted = true;
        }
        foreach (var projetoId in desejados)
            card.Projetos.Add(new CardProjeto { CardId = card.Id, ProjetoId = projetoId });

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
