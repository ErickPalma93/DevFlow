using DevFlow.Application.Abstractions;
using DevFlow.Infrastructure.Backup;
using DevFlow.Infrastructure.Persistence;
using DevFlow.Infrastructure.Repositories;
using DevFlow.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;

namespace DevFlow.Infrastructure;

public static class DependencyInjection
{
    /// <summary>Registra banco, repositórios, backup, relógio e usuário atual.</summary>
    /// <param name="caminhoSqlite">Caminho completo do devflow.db (usado quando Provider = Sqlite).</param>
    public static IServiceCollection AddDevFlowInfrastructure(this IServiceCollection services, DatabaseOptions opcoes, string caminhoSqlite)
    {
        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton<ICurrentUserService, LocalCurrentUserService>();
        return services.AddDevFlowPersistencia(o => ConfigurarProvedor(o, opcoes, caminhoSqlite));
    }

    /// <summary>Só a parte de dados. Os testes usam este método com um SQLite em memória.</summary>
    public static IServiceCollection AddDevFlowPersistencia(this IServiceCollection services, Action<DbContextOptionsBuilder> configurar)
    {
        services.AddDbContextFactory<DevFlowDbContext>(o =>
        {
            configurar(o);
            // Projetos nunca são apagados de verdade; o aviso de filtro em navegação obrigatória não se aplica.
            o.ConfigureWarnings(w => w.Ignore(CoreEventId.PossibleIncorrectRequiredNavigationWithQueryFilterInteractionWarning));
        });
        services.AddSingleton<ICardRepository, CardRepository>();
        services.AddSingleton<ICatalogoRepository, CatalogoRepository>();
        services.AddSingleton<IBackupService, BackupService>();
        services.AddSingleton<IDatabaseInitializer, DatabaseInitializer>();
        return services;
    }

    /// <summary>
    /// Escolhe o banco conforme appsettings.json (Database:Provider).
    /// É aqui que entra PostgreSQL ou SQL Server no futuro.
    /// </summary>
    private static void ConfigurarProvedor(DbContextOptionsBuilder o, DatabaseOptions opcoes, string caminhoSqlite)
    {
        switch (opcoes.Provider)
        {
            case var p when p.Equals(DatabaseProviders.Sqlite, StringComparison.OrdinalIgnoreCase):
                var conexao = string.IsNullOrWhiteSpace(opcoes.ConnectionString)
                    ? $"Data Source={caminhoSqlite}"
                    : opcoes.ConnectionString;
                o.UseSqlite(conexao);
                break;

            // FUTURO — PostgreSQL:
            //   1. Adicionar o pacote Npgsql.EntityFrameworkCore.PostgreSQL.
            //   2. o.UseNpgsql(opcoes.ConnectionString, x => x.MigrationsAssembly("DevFlow.Infrastructure.PostgreSql"));
            //   3. Gerar as migrations desse provedor num projeto separado.
            // FUTURO — SQL Server: igual, com Microsoft.EntityFrameworkCore.SqlServer e o.UseSqlServer(...).
            default:
                throw new NotSupportedException(
                    $"Banco '{opcoes.Provider}' ainda não é suportado. Use \"{DatabaseProviders.Sqlite}\" em Database:Provider.");
        }
    }
}
