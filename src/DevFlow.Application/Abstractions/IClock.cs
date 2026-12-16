using DevFlow.Domain.Rules;

namespace DevFlow.Application.Abstractions;

/// <summary>Relógio do sistema. Nos testes usamos um relógio falso.</summary>
public interface IClock
{
    DateTime UtcNow { get; }

    /// <summary>Fuso usado para exibir e filtrar datas.</summary>
    TimeZoneInfo Fuso { get; }
}

public static class ClockExtensions
{
    public static DateTime AgoraLocal(this IClock clock) => Datas.ParaLocal(clock.UtcNow, clock.Fuso);

    public static DateOnly HojeLocal(this IClock clock) => Datas.DiaLocal(clock.UtcNow, clock.Fuso);

    public static DateTime ParaLocal(this IClock clock, DateTime utc) => Datas.ParaLocal(utc, clock.Fuso);
}
