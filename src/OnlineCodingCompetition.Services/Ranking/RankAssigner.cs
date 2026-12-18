namespace OnlineCodingCompetition.Services.Ranking;

/// <summary>Слага места на вече подредените редове. Равните получават едно и също място (1, 1, 3).</summary>
internal static class RankAssigner
{
    public static IReadOnlyList<RankingRow> Assign(IReadOnlyList<RankingRow> ordered)
    {
        var result = new List<RankingRow>(ordered.Count);
        for (var i = 0; i < ordered.Count; i++)
        {
            var row = ordered[i];
            var tied = i > 0 && row.Score == ordered[i - 1].Score && row.Penalty == ordered[i - 1].Penalty;
            result.Add(row with { Rank = tied ? result[i - 1].Rank : i + 1 });
        }

        return result;
    }
}
