// Mirrors the reference's src/clock.ts
namespace SalesManagement.Domain;

public interface IClock { DateTime Now { get; } }

/// <summary>The browser clock: local wall-clock time.</summary>
public sealed class SystemClock : IClock
{
    public static SystemClock Instance { get; } = new();
    public DateTime Now => DateTime.Now;
}
