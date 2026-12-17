using DevFlow.Application.Abstractions;
using DevFlow.Domain.Common;
using DevFlow.Domain.Entities;
using DevFlow.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace DevFlow.Infrastructure.Persistence;

/// <summary>
/// Banco do DevFlow. Cuida sozinho de:
///  - auditoria (CreatedAt/UpdatedAt/CreatedBy/UpdatedBy) e RowVersion;
///  - soft delete (registros excluídos somem das consultas);
///  - filtro por dono: cada usuário só enxerga os próprios cards.
/// </summary>
public class DevFlowDbContext(
    DbContextOptions<DevFlowDbContext> options,
    IClock clock,
    ICurrentUserService currentUser) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Card> Cards => Set<Card>();
    public DbSet<Projeto> Projetos => Set<Projeto>();
    public DbSet<Empresa> Empresas => Set<Empresa>();
    public DbSet<CardProjeto> CardProjetos => Set<CardProjeto>();
    public DbSet<PullRequest> PullRequests => Set<PullRequest>();
    public DbSet<CardHistorico> CardHistoricos => Set<CardHistorico>();

    /// <summary>Usado no filtro global dos cards.</summary>
    public Guid CurrentUserId => currentUser.UserId;

    /// <summary>Desliga a auditoria automática (usado ao importar backup, para manter as datas originais).</summary>
    public bool AuditoriaDesligada { get; set; }

    protected override void ConfigureConventions(ModelConfigurationBuilder c)
    {
        // Datas sempre em UTC (o SQLite não guarda o "Kind").
        c.Properties<DateTime>().HaveConversion<UtcConverter>();
        c.Properties<DateTime?>().HaveConversion<UtcConverter>();

        // Enums gravados como texto: o banco fica legível e não quebra se a ordem mudar.
        c.Properties<Etapa>().HaveConversion<string>().HaveMaxLength(30);
        c.Properties<TipoCard>().HaveConversion<string>().HaveMaxLength(30);
        c.Properties<OrigemCard>().HaveConversion<string>().HaveMaxLength(20);
        c.Properties<UserRole>().HaveConversion<string>().HaveMaxLength(20);
    }

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<User>(e =>
        {
            e.ToTable("Users");
            e.Property(x => x.Name).HasMaxLength(200).IsRequired();
            e.Property(x => x.Email).HasMaxLength(200).IsRequired();
            e.HasQueryFilter(x => !x.IsDeleted);
        });

        b.Entity<Projeto>(e =>
        {
            e.ToTable("Projetos");
            e.Property(x => x.Nome).HasMaxLength(100).IsRequired();
            e.HasQueryFilter(x => !x.IsDeleted);
        });

        b.Entity<Empresa>(e =>
        {
            e.ToTable("Empresas");
            e.Property(x => x.Nome).HasMaxLength(200).IsRequired();
            e.HasIndex(x => x.Nome);
            e.HasQueryFilter(x => !x.IsDeleted);
        });

        b.Entity<Card>(e =>
        {
            e.ToTable("Cards");
            e.Property(x => x.Titulo).HasMaxLength(300).IsRequired();
            e.Property(x => x.NumeroChamado).HasMaxLength(50);
            e.Property(x => x.SolicitanteNome).HasMaxLength(200);
            e.Property(x => x.SolicitanteEmail).HasMaxLength(200);
            e.HasOne(x => x.Empresa).WithMany().HasForeignKey(x => x.EmpresaId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<User>().WithMany().HasForeignKey(x => x.OwnerUserId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.Projetos).WithOne().HasForeignKey(x => x.CardId).OnDelete(DeleteBehavior.Cascade);
            e.HasMany(x => x.PullRequests).WithOne().HasForeignKey(x => x.CardId).OnDelete(DeleteBehavior.Cascade);
            e.HasMany(x => x.Historico).WithOne().HasForeignKey(x => x.CardId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.OwnerUserId, x.Etapa });
            e.HasIndex(x => x.FinishedAt);
            // Cada usuário vê só os próprios cards, e nunca os excluídos.
            e.HasQueryFilter(x => !x.IsDeleted && x.OwnerUserId == CurrentUserId);
        });

        b.Entity<CardProjeto>(e =>
        {
            e.ToTable("CardProjetos");
            e.HasOne(x => x.Projeto).WithMany().HasForeignKey(x => x.ProjetoId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.CardId, x.ProjetoId });
            e.HasQueryFilter(x => !x.IsDeleted);
        });

        b.Entity<PullRequest>(e =>
        {
            e.ToTable("PullRequests");
            e.Property(x => x.Valor).HasMaxLength(500).IsRequired();
            e.Property(x => x.Rotulo).HasMaxLength(100);
            e.Ignore(x => x.EhUrl);
            e.Ignore(x => x.Texto);
            e.Ignore(x => x.Numero);
            e.Ignore(x => x.TextoCurto);
            e.HasQueryFilter(x => !x.IsDeleted);
        });

        b.Entity<CardHistorico>(e =>
        {
            e.ToTable("CardHistoricos");
            e.HasIndex(x => new { x.CardId, x.EntrouEm });
            e.HasQueryFilter(x => !x.IsDeleted);
        });

        // Comum a todas as entidades: Id gerado no cliente e token de concorrência.
        foreach (var tipo in b.Model.GetEntityTypes().Where(t => typeof(EntityBase).IsAssignableFrom(t.ClrType)))
        {
            b.Entity(tipo.ClrType).Property(nameof(EntityBase.Id)).ValueGeneratedNever();
            b.Entity(tipo.ClrType).Property(nameof(EntityBase.RowVersion)).IsConcurrencyToken();
        }
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        AplicarAuditoria();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        AplicarAuditoria();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private void AplicarAuditoria()
    {
        if (AuditoriaDesligada)
            return;

        var agora = clock.UtcNow;
        var usuario = currentUser.UserId;

        foreach (var entrada in ChangeTracker.Entries<EntityBase>())
        {
            var e = entrada.Entity;
            switch (entrada.State)
            {
                case EntityState.Added:
                    if (e.CreatedAt == default) e.CreatedAt = agora;
                    e.CreatedByUserId ??= usuario;
                    e.UpdatedAt = agora;
                    e.UpdatedByUserId = usuario;
                    e.RowVersion = Guid.NewGuid();
                    break;

                case EntityState.Deleted:
                    // Nada é apagado de verdade: vira soft delete.
                    entrada.State = EntityState.Modified;
                    e.IsDeleted = true;
                    e.UpdatedAt = agora;
                    e.UpdatedByUserId = usuario;
                    e.RowVersion = Guid.NewGuid();
                    break;

                case EntityState.Modified:
                    e.UpdatedAt = agora;
                    e.UpdatedByUserId = usuario;
                    e.RowVersion = Guid.NewGuid();
                    break;
            }
        }
    }

    private sealed class UtcConverter() : ValueConverter<DateTime, DateTime>(
        v => v.Kind == DateTimeKind.Local ? v.ToUniversalTime() : DateTime.SpecifyKind(v, DateTimeKind.Utc),
        v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
}
