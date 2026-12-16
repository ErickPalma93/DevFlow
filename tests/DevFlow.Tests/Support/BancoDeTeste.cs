using DevFlow.Application;
using DevFlow.Application.Abstractions;
using DevFlow.Application.Services;
using DevFlow.Infrastructure;
using DevFlow.Infrastructure.Persistence;
using DevFlow.Infrastructure.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DevFlow.Tests.Support;

/// <summary>App completo (serviços + EF Core) sobre um SQLite em memória, com migrations e seed.</summary>
public sealed class BancoDeTeste : IAsyncLifetime
{
    private readonly SqliteConnection _conexao = new("Data Source=:memory:");
    private ServiceProvider _sp = null!;

    public FakeClock Clock { get; } = new(Fuso.Local(2026, 12, 16, 17, 10));

    public ICardService Cards => _sp.GetRequiredService<ICardService>();
    public ICatalogoService Catalogo => _sp.GetRequiredService<ICatalogoService>();
    public IAnaliseService Analises => _sp.GetRequiredService<IAnaliseService>();
    public IRelatorioService Relatorios => _sp.GetRequiredService<IRelatorioService>();
    public IBackupService Backup => _sp.GetRequiredService<IBackupService>();

    public DevFlowDbContext NovoContexto() =>
        _sp.GetRequiredService<IDbContextFactory<DevFlowDbContext>>().CreateDbContext();

    public async Task InitializeAsync()
    {
        await _conexao.OpenAsync();
        var services = new ServiceCollection();
        services.AddSingleton<IClock>(Clock);
        services.AddSingleton<ICurrentUserService, LocalCurrentUserService>();
        services.AddDevFlowPersistencia(o => o.UseSqlite(_conexao));
        services.AddDevFlowApplication();
        _sp = services.BuildServiceProvider();
        await _sp.GetRequiredService<IDatabaseInitializer>().InicializarAsync();
    }

    public async Task DisposeAsync()
    {
        await _sp.DisposeAsync();
        await _conexao.DisposeAsync();
    }
}
