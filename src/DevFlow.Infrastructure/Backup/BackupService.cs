using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using DevFlow.Application.Abstractions;
using DevFlow.Domain.Common;
using DevFlow.Domain.Entities;
using DevFlow.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DevFlow.Infrastructure.Backup;

/// <summary>Conteúdo do arquivo de backup: todas as tabelas, inclusive registros excluídos.</summary>
public sealed class BackupArquivo
{
    public string App { get; set; } = "DevFlow";
    public int Versao { get; set; } = 1;
    public DateTime ExportadoEm { get; set; }
    public List<User> Users { get; set; } = [];
    public List<Modulo> Modulos { get; set; } = [];
    public List<Empresa> Empresas { get; set; } = [];
    public List<Card> Cards { get; set; } = [];
    public List<CardModulo> CardModulos { get; set; } = [];
    public List<PullRequest> PullRequests { get; set; } = [];
    public List<CardHistorico> Historico { get; set; } = [];
}

public sealed class BackupService(IDbContextFactory<DevFlowDbContext> factory, IClock clock) : IBackupService
{
    public const int VersaoAtual = 1;

    /// <summary>
    /// Grava só os campos simples das entidades (as navegações viram listas separadas no arquivo).
    /// </summary>
    public static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
        TypeInfoResolver = new DefaultJsonTypeInfoResolver
        {
            Modifiers =
            {
                info =>
                {
                    if (!typeof(EntityBase).IsAssignableFrom(info.Type)) return;
                    foreach (var p in info.Properties.ToList())
                    {
                        if (p.Set is null || EhNavegacao(p.PropertyType))
                            info.Properties.Remove(p);
                    }
                },
            },
        },
    };

    private static bool EhNavegacao(Type t) =>
        typeof(EntityBase).IsAssignableFrom(t) ||
        (t.IsGenericType && typeof(EntityBase).IsAssignableFrom(t.GetGenericArguments()[0]));

    public async Task<string> ExportarJsonAsync(CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        var arquivo = new BackupArquivo
        {
            Versao = VersaoAtual,
            ExportadoEm = clock.UtcNow,
            Users = await db.Users.IgnoreQueryFilters().AsNoTracking().ToListAsync(ct),
            Modulos = await db.Modulos.IgnoreQueryFilters().AsNoTracking().OrderBy(x => x.Ordem).ToListAsync(ct),
            Empresas = await db.Empresas.IgnoreQueryFilters().AsNoTracking().OrderBy(x => x.Nome).ToListAsync(ct),
            Cards = await db.Cards.IgnoreQueryFilters().AsNoTracking().OrderBy(x => x.CreatedAt).ToListAsync(ct),
            CardModulos = await db.CardModulos.IgnoreQueryFilters().AsNoTracking().ToListAsync(ct),
            PullRequests = await db.PullRequests.IgnoreQueryFilters().AsNoTracking().ToListAsync(ct),
            Historico = await db.CardHistoricos.IgnoreQueryFilters().AsNoTracking().OrderBy(x => x.EntrouEm).ToListAsync(ct),
        };
        return JsonSerializer.Serialize(arquivo, Json);
    }

    public async Task<ResultadoImportacao> ImportarJsonAsync(string json, CancellationToken ct = default)
    {
        BackupArquivo? dados;
        try
        {
            dados = JsonSerializer.Deserialize<BackupArquivo>(json, Json);
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException("Este arquivo não é um backup válido do DevFlow.", ex);
        }

        if (dados is null || dados.App != "DevFlow")
            throw new InvalidOperationException("Este arquivo não é um backup do DevFlow.");
        if (dados.Versao > VersaoAtual)
            throw new InvalidOperationException("Este backup foi feito por uma versão mais nova do DevFlow. Atualize o app primeiro.");

        await using var db = await factory.CreateDbContextAsync(ct);
        await using var transacao = await db.Database.BeginTransactionAsync(ct);

        // Apaga tudo (de verdade) e grava o conteúdo do backup, na ordem das chaves estrangeiras.
        await db.CardModulos.IgnoreQueryFilters().ExecuteDeleteAsync(ct);
        await db.PullRequests.IgnoreQueryFilters().ExecuteDeleteAsync(ct);
        await db.CardHistoricos.IgnoreQueryFilters().ExecuteDeleteAsync(ct);
        await db.Cards.IgnoreQueryFilters().ExecuteDeleteAsync(ct);
        await db.Empresas.IgnoreQueryFilters().ExecuteDeleteAsync(ct);
        await db.Modulos.IgnoreQueryFilters().ExecuteDeleteAsync(ct);
        await db.Users.IgnoreQueryFilters().ExecuteDeleteAsync(ct);

        db.AuditoriaDesligada = true;
        db.Users.AddRange(dados.Users);
        db.Modulos.AddRange(dados.Modulos);
        db.Empresas.AddRange(dados.Empresas);
        db.Cards.AddRange(dados.Cards);
        db.CardModulos.AddRange(dados.CardModulos);
        db.PullRequests.AddRange(dados.PullRequests);
        db.CardHistoricos.AddRange(dados.Historico);
        await db.SaveChangesAsync(ct);

        db.AuditoriaDesligada = false;
        await SeedData.AplicarAsync(db, ct); // garante o usuário local e os módulos
        await transacao.CommitAsync(ct);

        return new ResultadoImportacao(
            dados.Cards.Count(c => !c.IsDeleted),
            dados.Empresas.Count(e => !e.IsDeleted),
            dados.Modulos.Count(m => !m.IsDeleted));
    }
}
