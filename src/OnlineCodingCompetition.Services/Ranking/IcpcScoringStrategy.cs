namespace OnlineCodingCompetition.Services.Ranking;

using OnlineCodingCompetition.Data.Enums;

/// <summary>
/// ICPC: важи само напълно решената задача. Класирането е по брой решени задачи, а при равенство
/// по наказателно време: минутите от старта до решението плюс 20 минути за всеки грешен опит преди него.
/// Грешките при компилиране не се наказват.
/// </summary>
public class IcpcScoringStrategy : IScoringStrategy
{
    public const int PenaltyPerWrongAttempt = 20;

    public ScoringType Type => ScoringType.Icpc;

    public IReadOnlyList<RankingRow> Rank(RankingInput input)
    {
        var byUser = input.Submissions.ToLookup(s => s.UserId);

        var rows = input.Participants.Select(participant =>
        {
            var submissions = byUser[participant.UserId].OrderBy(s => s.SubmittedOn).ToList();
            var penalty = 0;
            var cells = input.Problems.Select(problem =>
            {
                var attempts = submissions.Where(s => s.ProblemId == problem.Id).ToList();
                var firstAccepted = attempts.FindIndex(s => s.Status == SubmissionStatus.Accepted);
                if (firstAccepted < 0)
                {
                    return new RankingCell(problem.Id, attempts.Count == 0 ? null : 0, attempts.Count, false, null);
                }

                var wrongBefore = attempts.Take(firstAccepted).Count(s => s.Status != SubmissionStatus.CompilationError);
                var minute = (int)(attempts[firstAccepted].SubmittedOn - input.StartTime).TotalMinutes;
                penalty += minute + (wrongBefore * PenaltyPerWrongAttempt);
                return new RankingCell(problem.Id, problem.MaxPoints, firstAccepted + 1, true, minute);
            }).ToList();

            return new RankingRow(0, participant, cells.Count(c => c.Solved), penalty, cells);
        });

        var ordered = rows
            .OrderByDescending(r => r.Score)
            .ThenBy(r => r.Penalty)
            .ThenBy(r => r.Participant.Name, StringComparer.CurrentCulture)
            .ToList();

        return RankAssigner.Assign(ordered);
    }
}
