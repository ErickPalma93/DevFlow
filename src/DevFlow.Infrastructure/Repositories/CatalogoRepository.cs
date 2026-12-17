using DevFlow.Application.Abstractions;
using DevFlow.Domain.Entities;
using DevFlow.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DevFlow.Infrastructure.Repositories;

public sealed class CatalogoRepository(IDbContextFactory<DevFlowDbContext> factory) : ICatalogoRepository
{
    public async Task<List<Projeto>> ListarProjetosAsync(CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        return await db.Projetos.AsNoTracking().OrderBy(m => m.Ordem).ToListAsync(ct);
    }

    public async Task<List<Empresa>> ListarEmpresasAsync(CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        return await db.Empresas.AsNoTracking().ToListAsync(ct);
    }

    public async Task<Empresa> ObterOuCriarEmpresaAsync(string nome, CancellationToken ct = default)
    {
        var limpo = nome.Trim();
        if (limpo.Length == 0)
            throw new ArgumentException("Nome da empresa vazio.", nameof(nome));

        await using var db = await factory.CreateDbContextAsync(ct);

        // A tabela é pequena: comparar em memória evita problemas de acento/maiúscula do SQLite.
        var existentes = await db.Empresas.ToListAsync(ct);
        var achada = existentes.FirstOrDefault(e => string.Equals(e.Nome.Trim(), limpo, StringComparison.CurrentCultureIgnoreCase));
        if (achada is not null)
            return achada;

        var nova = new Empresa { Nome = limpo };
        db.Empresas.Add(nova);
        await db.SaveChangesAsync(ct);
        return nova;
    }
}
