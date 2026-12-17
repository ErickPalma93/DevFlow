namespace DevFlow.Domain.Enums;

/// <summary>De onde veio o pedido.</summary>
public enum OrigemCard
{
    Nenhuma = 0,
    Email = 1,
    Teams = 2,
    Chamado = 3,
}

public static class OrigemCardExtensions
{
    public static readonly IReadOnlyList<OrigemCard> Todas =
        [OrigemCard.Nenhuma, OrigemCard.Email, OrigemCard.Teams, OrigemCard.Chamado];

    public static string Nome(this OrigemCard origem) => origem switch
    {
        OrigemCard.Nenhuma => "Nenhuma",
        OrigemCard.Email => "Email",
        OrigemCard.Teams => "Teams",
        OrigemCard.Chamado => "Chamado",
        _ => origem.ToString(),
    };

    /// <summary>Email e Chamado pedem a empresa.</summary>
    public static bool UsaEmpresa(this OrigemCard origem) => origem is OrigemCard.Email or OrigemCard.Chamado;
}
