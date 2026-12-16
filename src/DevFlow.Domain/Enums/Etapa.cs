namespace DevFlow.Domain.Enums;

/// <summary>Etapas do quadro, na ordem em que aparecem.</summary>
public enum Etapa
{
    EmEspera = 0,
    EmDesenvolvimento = 1,
    EmHomologacao = 2,
    Finalizados = 3,
}

public static class EtapaExtensions
{
    public static readonly IReadOnlyList<Etapa> Todas =
        [Etapa.EmEspera, Etapa.EmDesenvolvimento, Etapa.EmHomologacao, Etapa.Finalizados];

    public static readonly IReadOnlyList<Etapa> EmAndamento =
        [Etapa.EmEspera, Etapa.EmDesenvolvimento, Etapa.EmHomologacao];

    public static string Nome(this Etapa etapa) => etapa switch
    {
        Etapa.EmEspera => "Em Espera",
        Etapa.EmDesenvolvimento => "Em Desenvolvimento",
        Etapa.EmHomologacao => "Em Homologação",
        Etapa.Finalizados => "Finalizados",
        _ => etapa.ToString(),
    };

    /// <summary>Nome curto usado em "Tempo em cada etapa".</summary>
    public static string NomeCurto(this Etapa etapa) => etapa switch
    {
        Etapa.EmEspera => "Espera",
        Etapa.EmDesenvolvimento => "Desenvolvimento",
        Etapa.EmHomologacao => "Homologação",
        Etapa.Finalizados => "Finalizados",
        _ => etapa.ToString(),
    };

    public static Etapa? Anterior(this Etapa etapa) =>
        etapa == Etapa.EmEspera ? null : etapa - 1;

    public static Etapa? Proxima(this Etapa etapa) =>
        etapa == Etapa.Finalizados ? null : etapa + 1;
}
