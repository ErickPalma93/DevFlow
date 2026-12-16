using DevFlow.Application.Abstractions;

namespace DevFlow.Tests.Support;

public sealed class FakeClock(DateTime utcNow) : IClock
{
    public DateTime UtcNow { get; set; } = utcNow;
    public TimeZoneInfo Fuso => Support.Fuso.Brasilia;
}
