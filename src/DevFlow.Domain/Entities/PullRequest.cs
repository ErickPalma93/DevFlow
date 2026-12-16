using DevFlow.Domain.Common;

namespace DevFlow.Domain.Entities;

public class PullRequest : EntityBase
{
    public Guid CardId { get; set; }

    /// <summary>URL completa (https://...) ou só o número (ex.: 1100).</summary>
    public string Valor { get; set; } = "";

    public string? Rotulo { get; set; }

    public bool EhUrl =>
        Valor.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
        Valor.StartsWith("http://", StringComparison.OrdinalIgnoreCase);

    /// <summary>"#1100" para números, a própria URL para links.</summary>
    public static string Formatar(string valor)
    {
        var v = valor.Trim();
        var semHash = v.TrimStart('#');
        return semHash.Length > 0 && semHash.All(char.IsDigit) ? "#" + semHash : v;
    }

    public string Texto =>
        string.IsNullOrWhiteSpace(Rotulo) ? Formatar(Valor) : $"{Rotulo.Trim()} ({Formatar(Valor)})";
}
