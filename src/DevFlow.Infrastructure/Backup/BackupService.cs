using System.Text.Json;
using System.Text.Json.Nodes;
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
    public int Versao { get; set; } = BackupService.VersaoAtual;
    public DateTime ExportadoEm { get; set; }
    public List<User> Users { get; set; } = [];
    public List<Projeto> Projetos { get; set; } = [];
    public List<Empresa> Empresas { get; set; } = [];
    public List<Card> Cards { get; set; } = [];
    public List<CardProjeto> CardProjetos { get; set; } = [];
    public List<PullRequest> PullRequests { get; set; } = [];
    public List<CardHistorico> Historico { get; set; } = [];
}

public sealed class BackupService(IDbContextFactory<DevFlowDbContext> factory, IClock clock) : IBackupService
{
    /// <summary>
    /// 1 = primeira versão (módulos, "TeveChamado").
    /// 2 = projetos, origem (Email/Teams/Chamado) e card atual.
    /// </summary>
    public const int VersaoAtual = 2;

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
            Projetos = await db.Projetos.IgnoreQueryFilters().AsNoTracking().OrderBy(x => x.Ordem).ToListAsync(ct),
            Empresas = await db.Empresas.IgnoreQueryFilters().AsNoTracking().OrderBy(x => x.Nome).ToListAsync(ct),
            Cards = await db.Cards.IgnoreQueryFilters().AsNoTracking().OrderBy(x => x.CreatedAt).ToListAsync(ct),
            CardProjetos = await db.CardProjetos.IgnoreQueryFilters().AsNoTracking().ToListAsync(ct),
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
            dados = JsonNode.Parse(json) is JsonObject raiz
                ? AtualizarVersao(raiz).Deserialize<BackupArquivo>(Json)
                : null;
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException or FormatException)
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
        await db.CardProjetos.IgnoreQueryFilters().ExecuteDeleteAsync(ct);
        await db.PullRequests.IgnoreQueryFilters().ExecuteDeleteAsync(ct);
        await db.CardHistoricos.IgnoreQueryFilters().ExecuteDeleteAsync(ct);
        await db.Cards.IgnoreQueryFilters().ExecuteDeleteAsync(ct);
        await db.Empresas.IgnoreQueryFilters().ExecuteDeleteAsync(ct);
        await db.Projetos.IgnoreQueryFilters().ExecuteDeleteAsync(ct);
        await db.Users.IgnoreQueryFilters().ExecuteDeleteAsync(ct);

        db.AuditoriaDesligada = true;
        db.Users.AddRange(dados.Users);
        db.Projetos.AddRange(dados.Projetos);
        db.Empresas.AddRange(dados.Empresas);
        db.Cards.AddRange(dados.Cards);
        db.CardProjetos.AddRange(dados.CardProjetos);
        db.PullRequests.AddRange(dados.PullRequests);
        db.CardHistoricos.AddRange(dados.Historico);
        await db.SaveChangesAsync(ct);

        db.AuditoriaDesligada = false;
        await SeedData.AplicarAsync(db, ct); // garante o usuário local e os projetos
        await transacao.CommitAsync(ct);

        return new ResultadoImportacao(
            dados.Cards.Count(c => !c.IsDeleted),
            dados.Empresas.Count(e => !e.IsDeleted),
            dados.Projetos.Count(m => !m.IsDeleted));
    }

    /// <summary>
    /// Converte backups antigos para o formato atual.
    /// Versão 1: "Modulos"/"CardModulos"/"ModuloId" viram projetos e "TeveChamado" vira Origem = Chamado.
    /// </summary>
    private static JsonObject AtualizarVersao(JsonObject raiz)
    {
        var versao = raiz["Versao"]?.GetValue<int>() ?? 1;
        if (versao >= 2)
            return raiz;

        Renomear(raiz, "Modulos", "Projetos");
        Renomear(raiz, "CardModulos", "CardProjetos");
        foreach (var ligacao in (raiz["CardProjetos"] as JsonArray ?? []).OfType<JsonObject>())
            Renomear(ligacao, "ModuloId", "ProjetoId");

        foreach (var card in (raiz["Cards"] as JsonArray ?? []).OfType<JsonObject>())
        {
            var teveChamado = card["TeveChamado"]?.GetValue<bool>() ?? false;
            card.Remove("TeveChamado");
            card["Origem"] = teveChamado ? "Chamado" : "Nenhuma";
        }

        raiz["Versao"] = 2;
        return raiz;
    }

    private static void Renomear(JsonObject obj, string de, string para)
    {
        if (!obj.TryGetPropertyValue(de, out var valor))
            return;
        obj.Remove(de);
        obj[para] = valor;
    }
}
