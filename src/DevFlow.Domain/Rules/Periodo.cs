namespace DevFlow.Domain.Rules;

public enum TipoPeriodo
{
    Dia = 0,
    Semana = 1,
    Mes = 2,
}

/// <summary>
/// Intervalo de datas locais: <see cref="Inicio"/> incluído, <see cref="Fim"/> excluído.
/// A semana vai de segunda a domingo.
/// </summary>
public sealed record Periodo(TipoPeriodo Tipo, DateOnly Inicio, DateOnly Fim)
{
    /// <summary>Último dia do período (incluído).</summary>
    public DateOnly UltimoDia => Fim.AddDays(-1);

    public static Periodo Dia(DateOnly data) => new(TipoPeriodo.Dia, data, data.AddDays(1));

    public static Periodo Semana(DateOnly data)
    {
        // DayOfWeek: domingo = 0. Queremos segunda = 0 ... domingo = 6.
        var diasDesdeSegunda = ((int)data.DayOfWeek + 6) % 7;
        var segunda = data.AddDays(-diasDesdeSegunda);
        return new(TipoPeriodo.Semana, segunda, segunda.AddDays(7));
    }

    public static Periodo Mes(int ano, int mes)
    {
        var inicio = new DateOnly(ano, mes, 1);
        return new(TipoPeriodo.Mes, inicio, inicio.AddMonths(1));
    }

    public static Periodo Mes(DateOnly data) => Mes(data.Year, data.Month);

    public static Periodo De(TipoPeriodo tipo, DateOnly referencia) => tipo switch
    {
        TipoPeriodo.Dia => Dia(referencia),
        TipoPeriodo.Semana => Semana(referencia),
        _ => Mes(referencia),
    };

    public DateTime InicioUtc(TimeZoneInfo fuso) => Datas.ParaUtc(Inicio.ToDateTime(TimeOnly.MinValue), fuso);

    public DateTime FimUtc(TimeZoneInfo fuso) => Datas.ParaUtc(Fim.ToDateTime(TimeOnly.MinValue), fuso);

    /// <summary>True se o instante UTC cai dentro do período (no fuso local).</summary>
    public bool Contem(DateTime utc, TimeZoneInfo fuso)
    {
        var dia = Datas.DiaLocal(utc, fuso);
        return dia >= Inicio && dia < Fim;
    }

    public bool Contem(DateTime? utc, TimeZoneInfo fuso) => utc.HasValue && Contem(utc.Value, fuso);

    /// <summary>Texto do cabeçalho do relatório.</summary>
    public string Descricao() => Tipo switch
    {
        TipoPeriodo.Dia => $"DIA {Datas.FormatarData(Inicio)}",
        TipoPeriodo.Semana => $"SEMANA DE {Datas.FormatarData(Inicio)} A {Datas.FormatarData(UltimoDia)}",
        _ => $"MÊS DE {Datas.NomeMes(Inicio.Month).ToUpperInvariant()} DE {Inicio.Year} ({Datas.FormatarData(Inicio)} A {Datas.FormatarData(UltimoDia)})",
    };
}
