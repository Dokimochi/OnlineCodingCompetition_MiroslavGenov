namespace OnlineCodingCompetition.Services.Ranking;

using OnlineCodingCompetition.Data.Enums;

/// <summary>IOI: за всяка задача се взимат най-добрите точки; класирането е по сбора им.</summary>
public class IoiScoringStrategy : IScoringStrategy
{
    public ScoringType Type => ScoringType.Ioi;

    public IReadOnlyList<RankingRow> Rank(RankingInput input)
    {
        var byUser = input.Submissions.ToLookup(s => s.UserId);

        var rows = input.Participants.Select(participant =>
        {
            var submissions = byUser[participant.UserId].ToList();
            var cells = input.Problems.Select(problem =>
            {
                var attempts = submissions.Where(s => s.ProblemId == problem.Id).ToList();
                int? best = attempts.Count == 0 ? null : attempts.Max(s => s.Points);
                return new RankingCell(problem.Id, best, attempts.Count, best == problem.MaxPoints && problem.MaxPoints > 0, null);
            }).ToList();

            return new RankingRow(0, participant, cells.Sum(c => c.Points ?? 0), 0, cells);
        });

        var ordered = rows
            .OrderByDescending(r => r.Score)
            .ThenBy(r => r.Participant.Name, StringComparer.CurrentCulture)
            .ToList();

        return RankAssigner.Assign(ordered);
    }
}
