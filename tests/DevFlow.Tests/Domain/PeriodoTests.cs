using DevFlow.Domain.Rules;
using DevFlow.Tests.Support;

namespace DevFlow.Tests.Domain;

public class PeriodoTests
{
    [Fact]
    public void Dia_vai_da_meia_noite_ate_a_meia_noite_seguinte()
    {
        var p = Periodo.Dia(new DateOnly(2026, 12, 16));

        Assert.Equal(new DateOnly(2026, 12, 16), p.Inicio);
        Assert.Equal(new DateOnly(2026, 12, 17), p.Fim);
        Assert.Equal("DIA 16/12/2026", p.Descricao());
    }

    [Theory]
    [InlineData(2026, 12, 14)] // segunda
    [InlineData(2026, 12, 16)] // quarta
    [InlineData(2026, 12, 20)] // domingo
    public void Semana_vai_de_segunda_a_domingo(int ano, int mes, int dia)
    {
        var p = Periodo.Semana(new DateOnly(ano, mes, dia));

        Assert.Equal(new DateOnly(2026, 12, 14), p.Inicio);
        Assert.Equal(DayOfWeek.Monday, p.Inicio.DayOfWeek);
        Assert.Equal(new DateOnly(2026, 12, 20), p.UltimoDia);
        Assert.Equal(DayOfWeek.Sunday, p.UltimoDia.DayOfWeek);
        Assert.Equal("SEMANA DE 14/12/2026 A 20/12/2026", p.Descricao());
    }

    [Fact]
    public void Semana_que_vira_o_ano()
    {
        var p = Periodo.Semana(new DateOnly(2027, 1, 1)); // sexta

        Assert.Equal(new DateOnly(2026, 12, 28), p.Inicio);
        Assert.Equal(new DateOnly(2027, 1, 3), p.UltimoDia);
    }

    [Fact]
    public void Mes_vai_do_dia_1_ao_ultimo_dia()
    {
        var p = Periodo.Mes(new DateOnly(2026, 2, 10));

        Assert.Equal(new DateOnly(2026, 2, 1), p.Inicio);
        Assert.Equal(new DateOnly(2026, 2, 28), p.UltimoDia);
        Assert.Equal(new DateOnly(2026, 3, 1), p.Fim);
        Assert.StartsWith("MÊS DE FEVEREIRO DE 2026", p.Descricao());
    }

    [Fact]
    public void Contem_usa_o_dia_local()
    {
        var tz = Fuso.Brasilia;
        var dezembro = Periodo.Mes(2026, 12);

        // 30/11 22:00 local = 01/12 01:00 UTC: ainda é novembro para o usuário.
        Assert.False(dezembro.Contem(Fuso.Local(2026, 11, 30, 22, 0), tz));
        Assert.True(dezembro.Contem(Fuso.Local(2026, 12, 1, 0, 0), tz));
        Assert.True(dezembro.Contem(Fuso.Local(2026, 12, 31, 23, 59), tz));
        Assert.False(dezembro.Contem(Fuso.Local(2027, 1, 1, 0, 0), tz));
        Assert.False(dezembro.Contem((DateTime?)null, tz));
    }

    [Fact]
    public void Inicio_e_fim_em_utc()
    {
        var p = Periodo.Dia(new DateOnly(2026, 12, 16));

        Assert.Equal(new DateTime(2026, 12, 16, 3, 0, 0, DateTimeKind.Utc), p.InicioUtc(Fuso.Brasilia));
        Assert.Equal(new DateTime(2026, 12, 17, 3, 0, 0, DateTimeKind.Utc), p.FimUtc(Fuso.Brasilia));
    }
}
