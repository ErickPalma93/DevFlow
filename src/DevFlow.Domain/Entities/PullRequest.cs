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

    /// <summary>Número do PR tirado do link (".../pullrequest/1100" ou ".../pull/1100" → "#1100").</summary>
    public string? Numero
    {
        get
        {
            var v = Valor.Trim().TrimEnd('/');
            var semHash = v.TrimStart('#');
            if (semHash.Length > 0 && semHash.All(char.IsDigit))
                return "#" + semHash;
            if (!EhUrl)
                return null;

            var caminho = v.Split('?', '#')[0].TrimEnd('/');
            var ultimo = caminho[(caminho.LastIndexOf('/') + 1)..];
            return ultimo.Length > 0 && ultimo.All(char.IsDigit) ? "#" + ultimo : null;
        }
    }

    /// <summary>Texto curto para o card do quadro: "#1100 · Ajuste da tela", "Ajuste da tela", "#1100" ou "PR".</summary>
    public string TextoCurto
    {
        get
        {
            var partes = new[] { Numero, string.IsNullOrWhiteSpace(Rotulo) ? null : Rotulo.Trim() }
                .Where(p => p is not null).ToList();
            return partes.Count == 0 ? (EhUrl ? "PR" : Valor.Trim()) : string.Join(" · ", partes);
        }
    }

    public string Texto =>
        string.IsNullOrWhiteSpace(Rotulo) ? Formatar(Valor) : $"{Rotulo.Trim()} ({Formatar(Valor)})";
}
