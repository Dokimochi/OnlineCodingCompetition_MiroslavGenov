namespace OnlineCodingCompetition.Services.Ranking;

using OnlineCodingCompetition.Data.Enums;

/// <summary>Връща стратегията за класиране според типа на състезанието.</summary>
public class ScoringStrategyFactory
{
    private readonly Dictionary<ScoringType, IScoringStrategy> strategies;

    public ScoringStrategyFactory(IEnumerable<IScoringStrategy> strategies)
    {
        this.strategies = strategies.ToDictionary(s => s.Type);
    }

    public IScoringStrategy Get(ScoringType type) =>
        this.strategies.TryGetValue(type, out var strategy)
            ? strategy
            : throw new InvalidOperationException($"Няма правило за класиране от тип {type}.");
}
