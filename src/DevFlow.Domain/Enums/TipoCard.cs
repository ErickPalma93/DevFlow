namespace DevFlow.Domain.Enums;

public enum TipoCard
{
    NovoDesenvolvimento = 0,
    Correcao = 1,
}

public static class TipoCardExtensions
{
    public static string Nome(this TipoCard tipo) => tipo switch
    {
        TipoCard.NovoDesenvolvimento => "Novo desenvolvimento",
        TipoCard.Correcao => "Correção",
        _ => tipo.ToString(),
    };

    public static string NomeCurto(this TipoCard tipo) => tipo switch
    {
        TipoCard.NovoDesenvolvimento => "Novo",
        TipoCard.Correcao => "Correção",
        _ => tipo.ToString(),
    };
}
