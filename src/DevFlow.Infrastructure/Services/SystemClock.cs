using DevFlow.Application.Abstractions;

namespace DevFlow.Infrastructure.Services;

public sealed class SystemClock : IClock
{
    public DateTime UtcNow => DateTime.UtcNow;
    public TimeZoneInfo Fuso => TimeZoneInfo.Local;
}
