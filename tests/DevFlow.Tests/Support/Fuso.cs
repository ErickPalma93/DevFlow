namespace DevFlow.Tests.Support;

public static class Fuso
{
    /// <summary>UTC-3 fixo (como Brasília), igual em qualquer máquina que rode os testes.</summary>
    public static readonly TimeZoneInfo Brasilia =
        TimeZoneInfo.CreateCustomTimeZone("Teste/UTC-3", TimeSpan.FromHours(-3), "UTC-3", "UTC-3");

    /// <summary>Converte um horário local (UTC-3) para UTC.</summary>
    public static DateTime Local(int ano, int mes, int dia, int hora = 12, int minuto = 0) =>
        new DateTime(ano, mes, dia, hora, minuto, 0, DateTimeKind.Utc).AddHours(3);
}
