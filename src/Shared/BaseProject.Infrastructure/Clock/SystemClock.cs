using BaseProject.SharedKernel.Interfaces;

namespace BaseProject.Infrastructure.Clock;

/// <summary>
/// Default implementation of IClock that returns real system time.
/// Replace with a fake in tests to control time.
/// </summary>
public sealed class SystemClock : IClock
{
    public DateTime UtcNow => DateTime.UtcNow;
}
