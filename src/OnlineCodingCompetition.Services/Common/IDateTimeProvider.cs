namespace OnlineCodingCompetition.Services.Common;

/// <summary>Текущото време. Отделено е, за да могат тестовете да проверяват сроковете с фиксирана дата.</summary>
public interface IDateTimeProvider
{
    DateTime UtcNow { get; }
}

public class DateTimeProvider : IDateTimeProvider
{
    public DateTime UtcNow => DateTime.UtcNow;
}
