using DevFlow.Application.Dtos;

namespace DevFlow.Application.Calculos;

public static class Meses
{
    /// <summary>
    /// Meses para os dropdowns: do mês atual para trás, até o mais antigo com dados
    /// (mostra pelo menos <paramref name="minimo"/> meses).
    /// </summary>
    public static IReadOnlyList<MesDto> Listar(DateOnly hoje, IEnumerable<DateOnly> datasComDados, int minimo = 12)
    {
        var atual = new DateOnly(hoje.Year, hoje.Month, 1);
        var maisAntigo = atual.AddMonths(-(minimo - 1));
        foreach (var d in datasComDados)
        {
            var m = new DateOnly(d.Year, d.Month, 1);
            if (m < maisAntigo) maisAntigo = m;
        }

        var lista = new List<MesDto>();
        for (var m = atual; m >= maisAntigo; m = m.AddMonths(-1))
            lista.Add(new MesDto(m.Year, m.Month));
        return lista;
    }
}
