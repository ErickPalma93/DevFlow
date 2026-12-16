using System.Globalization;

namespace DevFlow.Domain.Rules;

/// <summary>Conversões de data. O banco guarda UTC; a tela mostra e filtra no fuso local.</summary>
public static class Datas
{
    public static DateTime ParaLocal(DateTime utc, TimeZoneInfo fuso) =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), fuso);

    public static DateTime ParaUtc(DateTime local, TimeZoneInfo fuso)
    {
        var semFuso = DateTime.SpecifyKind(local, DateTimeKind.Unspecified);
        // Em fusos com horário de verão, a meia-noite pode não existir: avança até um horário válido.
        while (fuso.IsInvalidTime(semFuso))
            semFuso = semFuso.AddMinutes(30);
        return TimeZoneInfo.ConvertTimeToUtc(semFuso, fuso);
    }

    public static DateOnly DiaLocal(DateTime utc, TimeZoneInfo fuso) =>
        DateOnly.FromDateTime(ParaLocal(utc, fuso));

    public static string FormatarData(DateTime utc, TimeZoneInfo fuso) =>
        ParaLocal(utc, fuso).ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);

    public static string FormatarDataHora(DateTime utc, TimeZoneInfo fuso) =>
        ParaLocal(utc, fuso).ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture);

    /// <summary>"16/12/2026" (sempre com barra, independente da cultura do Windows).</summary>
    public static string FormatarData(DateOnly data) => data.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);

    public static string FormatarData(DateTime local) => local.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);

    public static string FormatarDataHora(DateTime local) => local.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture);

    private static readonly string[] NomesMeses =
    [
        "janeiro", "fevereiro", "março", "abril", "maio", "junho",
        "julho", "agosto", "setembro", "outubro", "novembro", "dezembro",
    ];

    /// <summary>"dezembro".</summary>
    public static string NomeMes(int mes) => NomesMeses[mes - 1];

    /// <summary>"Dezembro de 2026".</summary>
    public static string NomeMesAno(int ano, int mes)
    {
        var nome = NomeMes(mes);
        return char.ToUpperInvariant(nome[0]) + nome[1..] + " de " + ano;
    }
}
