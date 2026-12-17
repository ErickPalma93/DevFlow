using DevFlow.Application.Abstractions;
using DevFlow.Domain.Entities;
using DevFlow.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DevFlow.Infrastructure.Repositories;

/// <summary>
/// Cada operação abre e fecha o próprio DbContext (o app fica aberto o dia todo,
/// e um contexto de vida longa acumularia dados velhos).
/// O filtro por dono e por excluídos vem do DbContext.
/// </summary>
public sealed class CardRepository(IDbContextFactory<DevFlowDbContext> factory) : ICardRepository
{
    private static IQueryable<Card> ComTudo(DevFlowDbContext db) =>
        db.Cards
            .Include(c => c.Empresa)
            .Include(c => c.Projetos).ThenInclude(m => m.Projeto)
            .Include(c => c.PullRequests)
            .Include(c => c.Historico)
            .AsSplitQuery();

    public async Task<List<Card>> ListarAsync(CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        return await ComTudo(db).AsNoTracking().ToListAsync(ct);
    }

    public async Task<Card?> ObterAsync(Guid id, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        return await ComTudo(db).AsNoTracking().FirstOrDefaultAsync(c => c.Id == id, ct);
    }

    public async Task AdicionarAsync(Card card, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        db.Cards.Add(card);
        await db.SaveChangesAsync(ct);
    }

    public async Task<bool> AlterarAsync(Guid id, Action<Card> alteracao, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        var card = await ComTudo(db).FirstOrDefaultAsync(c => c.Id == id, ct);
        if (card is null)
            return false;

        alteracao(card);
        await db.SaveChangesAsync(ct);
        return true;
    }
}
