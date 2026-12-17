namespace DevFlow.Application.Dtos;

public sealed record BarraDto(string Rotulo, int Valor);

/// <summary>Uma barra dupla do gráfico dos últimos meses.</summary>
public sealed record MesTipoDto(string Rotulo, int Novos, int Correcoes);

public sealed record AnaliseMesDto(
    int Ano,
    int Mes,
    int Finalizados,
    int FinalizadosNovos,
    int FinalizadosCorrecoes,
    int EmEspera,
    int EmDesenvolvimento,
    int EmHomologacao,
    IReadOnlyList<BarraDto> Novos,
    IReadOnlyList<BarraDto> Correcoes,
    IReadOnlyList<MesTipoDto> UltimosMeses)
{
    /// <summary>Em Espera + Em Desenvolvimento + Em Homologação (agora).</summary>
    public int EmAndamento => EmEspera + EmDesenvolvimento + EmHomologacao;
}

public sealed record RelatorioDto(string Texto, string NomeArquivo);
