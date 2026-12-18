namespace OnlineCodingCompetition.Services.Ranking;

using OnlineCodingCompetition.Data.Enums;

/// <summary>
/// Шаблон Strategy: правило за класиране. Състезанието избира правилото чрез Contest.ScoringType,
/// а ScoringStrategyFactory връща съответната реализация. Нов формат на класиране се добавя
/// с нов клас, без промени в останалия код.
/// </summary>
public interface IScoringStrategy
{
    ScoringType Type { get; }

    IReadOnlyList<RankingRow> Rank(RankingInput input);
}
