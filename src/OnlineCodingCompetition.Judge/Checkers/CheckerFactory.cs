namespace OnlineCodingCompetition.Judge.Checkers;

using OnlineCodingCompetition.Data.Enums;

/// <summary>Избира стратегията за сравняване според типа, зададен на задачата.</summary>
public class CheckerFactory
{
    private readonly Dictionary<CheckerType, IOutputChecker> checkers;

    public CheckerFactory(IEnumerable<IOutputChecker> checkers)
    {
        this.checkers = checkers.ToDictionary(c => c.Type);
    }

    public IOutputChecker Get(CheckerType type) =>
        this.checkers.TryGetValue(type, out var checker)
            ? checker
            : throw new InvalidOperationException($"Няма начин за сравняване от тип {type}.");
}
