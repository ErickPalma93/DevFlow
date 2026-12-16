using DevFlow.Application.Dtos;
using DevFlow.Domain.Enums;

namespace DevFlow.Application.Services;

/// <summary>Tudo que a UI pode fazer com cards. A UI nunca acessa o banco diretamente.</summary>
public interface ICardService
{
    /// <summary>Quadro com as 4 colunas. Finalizados mostra só o mês escolhido.</summary>
    Task<QuadroDto> ObterQuadroAsync(string? busca, int anoFinalizados, int mesFinalizados, CancellationToken ct = default);

    Task<CardDetalheDto?> ObterAsync(Guid id, CancellationToken ct = default);

    /// <summary>Cria ou atualiza. Retorna o Id do card.</summary>
    Task<Guid> SalvarAsync(CardFormDto form, CancellationToken ct = default);

    Task MoverAsync(Guid id, Etapa novaEtapa, CancellationToken ct = default);

    /// <summary>Exclusão lógica (soft delete).</summary>
    Task ExcluirAsync(Guid id, CancellationToken ct = default);
}

public interface ICatalogoService
{
    Task<IReadOnlyList<ModuloDto>> ListarModulosAsync(CancellationToken ct = default);

    Task<IReadOnlyList<EmpresaDto>> ListarEmpresasAsync(CancellationToken ct = default);
}

public interface IAnaliseService
{
    Task<AnaliseMesDto> ObterAsync(int ano, int mes, CancellationToken ct = default);

    /// <summary>Meses disponíveis no dropdown.</summary>
    Task<IReadOnlyList<MesDto>> ListarMesesAsync(CancellationToken ct = default);
}

public interface IRelatorioService
{
    Task<RelatorioDto> GerarAsync(Domain.Rules.TipoPeriodo tipo, DateOnly referencia, CancellationToken ct = default);
}
