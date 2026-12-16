namespace DevFlow.App.Services;

/// <summary>
/// Tudo que depende do sistema operacional (abrir link, área de transferência, salvar/abrir arquivo).
/// Os componentes Razor só usam esta interface, nunca as APIs do MAUI diretamente.
/// </summary>
public interface IPlataformaService
{
    string PastaDados { get; }
    string CaminhoBanco { get; }
    string Versao { get; }

    /// <summary>Abre o link no navegador padrão.</summary>
    Task AbrirLinkAsync(string url);

    Task CopiarTextoAsync(string texto);

    /// <summary>Mostra a janela "Salvar como". Retorna o caminho salvo ou null se a pessoa cancelou.</summary>
    Task<string?> SalvarArquivoAsync(string nomeSugerido, string conteudo, CancellationToken ct = default);

    /// <summary>Mostra a janela "Abrir" para um .json. Retorna o conteúdo ou null se a pessoa cancelou.</summary>
    Task<string?> LerArquivoJsonAsync(CancellationToken ct = default);

    Task AbrirPastaDadosAsync();

    /// <summary>Grava uma cópia na subpasta "backups" da pasta de dados. Retorna o caminho.</summary>
    Task<string> SalvarCopiaDeSegurancaAsync(string nomeArquivo, string conteudo);
}

/// <summary>Onde ficam os dados do app.</summary>
public sealed record CaminhosDoApp(string PastaDados)
{
    public string CaminhoBanco => Path.Combine(PastaDados, "devflow.db");
    public string PastaBackups => Path.Combine(PastaDados, "backups");
}

/// <summary>Problemas na abertura do app (ex.: banco inacessível), mostrados numa faixa no topo.</summary>
public static class AppStatus
{
    public static string? ErroInicializacao { get; set; }
}
