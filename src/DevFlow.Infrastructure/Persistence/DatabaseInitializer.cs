using DevFlow.Application.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace DevFlow.Infrastructure.Persistence;

public sealed class DatabaseInitializer(IDbContextFactory<DevFlowDbContext> factory) : IDatabaseInitializer
{
    public async Task InicializarAsync(CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        await db.Database.MigrateAsync(ct); // cria ou atualiza o banco
        await SeedData.AplicarAsync(db, ct);
    }
}
