using DevFlow.Application.Abstractions;
using DevFlow.Application.Calculos;
using DevFlow.Application.Dtos;
using DevFlow.Domain.Rules;

namespace DevFlow.Application.Services;

public sealed class CatalogoService(ICatalogoRepository catalogo) : ICatalogoService
{
    public async Task<IReadOnlyList<ProjetoDto>> ListarProjetosAsync(CancellationToken ct = default) =>
        (await catalogo.ListarProjetosAsync(ct))
            .Where(m => m.IsActive)
            .OrderBy(m => m.Ordem).ThenBy(m => m.Nome)
            .Select(m => new ProjetoDto(m.Id, m.Nome))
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
    public async Task<RelatorioDto> GerarAsync(int ano, int mes, CancellationToken ct = default) =>
        RelatorioBuilder.Gerar(await cards.ListarAsync(ct), ano, mes, clock.UtcNow, clock.Fuso);

    public async Task<IReadOnlyList<MesDto>> ListarMesesAsync(CancellationToken ct = default)
    {
        var todos = await cards.ListarAsync(ct);
        return Meses.Listar(clock.HojeLocal(), todos.Select(c => Datas.DiaLocal(c.CreatedAt, clock.Fuso)));
    }
}
