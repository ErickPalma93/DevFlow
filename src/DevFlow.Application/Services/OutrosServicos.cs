using DevFlow.Application.Abstractions;
using DevFlow.Application.Calculos;
using DevFlow.Application.Dtos;
using DevFlow.Domain.Rules;

namespace DevFlow.Application.Services;

public sealed class CatalogoService(ICatalogoRepository catalogo) : ICatalogoService
{
    public async Task<IReadOnlyList<ModuloDto>> ListarModulosAsync(CancellationToken ct = default) =>
        (await catalogo.ListarModulosAsync(ct))
            .Where(m => m.IsActive)
            .OrderBy(m => m.Ordem).ThenBy(m => m.Nome)
            .Select(m => new ModuloDto(m.Id, m.Nome))
            .ToList();

    public async Task<IReadOnlyList<EmpresaDto>> ListarEmpresasAsync(CancellationToken ct = default) =>
        (await catalogo.ListarEmpresasAsync(ct))
            .OrderBy(e => e.Nome, StringComparer.CurrentCultureIgnoreCase)
            .Select(e => new EmpresaDto(e.Id, e.Nome))
            .ToList();
}

public sealed class AnaliseService(ICardRepository cards, IClock clock) : IAnaliseService
{
    public async Task<AnaliseMesDto> ObterAsync(int ano, int mes, CancellationToken ct = default) =>
        AnaliseCalculator.Calcular(await cards.ListarAsync(ct), ano, mes, clock.UtcNow, clock.Fuso);

    public async Task<IReadOnlyList<MesDto>> ListarMesesAsync(CancellationToken ct = default)
    {
        var todos = await cards.ListarAsync(ct);
        return Meses.Listar(clock.HojeLocal(), todos.Select(c => Datas.DiaLocal(c.CreatedAt, clock.Fuso)));
    }
}

public sealed class RelatorioService(ICardRepository cards, IClock clock) : IRelatorioService
{
    public async Task<RelatorioDto> GerarAsync(TipoPeriodo tipo, DateOnly referencia, CancellationToken ct = default) =>
        RelatorioBuilder.Gerar(await cards.ListarAsync(ct), Periodo.De(tipo, referencia), clock.UtcNow, clock.Fuso);
}
