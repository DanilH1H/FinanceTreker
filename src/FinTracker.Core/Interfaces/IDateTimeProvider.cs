using FinTracker.Core.Models;

namespace FinTracker.Core.Interfaces;

public interface IDateTimeProvider
{
    DateOnly Today { get; }
    DateTime Now { get; }
}

public sealed class SystemDateTimeProvider : IDateTimeProvider
{
    public DateOnly Today => DateOnly.FromDateTime(DateTime.Today);
    public DateTime Now => DateTime.Now;
}
