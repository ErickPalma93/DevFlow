namespace DevFlow.Application.Dtos;

public sealed record BarraDto(string Rotulo, int Valor);

public sealed record AnaliseMesDto(
    int Ano,
    int Mes,
    int Finalizados,
    int ChamadosFinalizados,
    int NovosDesenvolvimentos,
    int Correcoes,
    int CriadosNoMes,
    double? MediaDiasInicioAoFim,
    IReadOnlyList<BarraDto> FinalizadosPorModulo,
    IReadOnlyList<BarraDto> ChamadosPorEmpresa,
    IReadOnlyList<BarraDto> CardsPorEtapa);

public sealed record RelatorioDto(string Texto, string NomeArquivo);
