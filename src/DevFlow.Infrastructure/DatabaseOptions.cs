namespace DevFlow.Infrastructure;

/// <summary>Seção "Database" do appsettings.json.</summary>
public sealed class DatabaseOptions
{
    public const string Secao = "Database";

    /// <summary>"Sqlite" (hoje). Futuro: "PostgreSQL" ou "SqlServer".</summary>
    public string Provider { get; set; } = DatabaseProviders.Sqlite;

    /// <summary>Opcional. Para SQLite, se vazio, usa o arquivo devflow.db na pasta de dados do app.</summary>
    public string? ConnectionString { get; set; }
}

public static class DatabaseProviders
{
    public const string Sqlite = "Sqlite";
    public const string PostgreSql = "PostgreSQL";
    public const string SqlServer = "SqlServer";
}
