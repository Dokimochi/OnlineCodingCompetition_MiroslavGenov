namespace OnlineCodingCompetition.Tests.Infrastructure;

using OnlineCodingCompetition.Services.Common;

/// <summary>Часовник с фиксирано време, за да се проверяват сроковете.</summary>
public class FakeClock : IDateTimeProvider
{
    public FakeClock(DateTime utcNow)
    {
        this.UtcNow = utcNow;
    }

    public DateTime UtcNow { get; set; }
}
