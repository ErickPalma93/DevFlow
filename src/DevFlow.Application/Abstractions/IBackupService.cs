namespace DevFlow.Application.Abstractions;

public sealed record ResultadoImportacao(int Cards, int Empresas, int Projetos);

/// <summary>Exporta e importa todos os dados em JSON.</summary>
public interface IBackupService
{
    Task<string> ExportarJsonAsync(CancellationToken ct = default);

    /// <summary>Substitui todos os dados atuais pelos do backup.</summary>
    Task<ResultadoImportacao> ImportarJsonAsync(string json, CancellationToken ct = default);
}

/// <summary>Cria/atualiza o banco (migrations) e grava os dados iniciais.</summary>
public interface IDatabaseInitializer
{
    Task InicializarAsync(CancellationToken ct = default);
}
