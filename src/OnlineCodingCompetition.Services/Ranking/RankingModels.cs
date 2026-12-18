namespace OnlineCodingCompetition.Services.Ranking;

using OnlineCodingCompetition.Data.Enums;
using OnlineCodingCompetition.Services.Contests;

public record RankingProblem(int Id, string Label, string Title, int MaxPoints);

public record RankingParticipant(string UserId, string Name, string? School, byte? Grade);

/// <summary>Проверено решение, подадено по време на състезанието.</summary>
public record RankingSubmission(string UserId, int ProblemId, DateTime SubmittedOn, SubmissionStatus Status, int Points);

public record RankingInput(
    DateTime StartTime,
    IReadOnlyList<RankingProblem> Problems,
    IReadOnlyList<RankingParticipant> Participants,
    IReadOnlyList<RankingSubmission> Submissions);

/// <summary>Резултатът на един участник по една задача.</summary>
/// <param name="Points">Най-добрите точки; празно, ако не е изпращал.</param>
/// <param name="Attempts">Брой изпратени решения.</param>
/// <param name="SolvedAtMinute">Минута от началото, в която задачата е решена напълно.</param>
public record RankingCell(int ProblemId, int? Points, int Attempts, bool Solved, int? SolvedAtMinute);

/// <param name="Score">Точки (IOI) или брой решени задачи (ICPC).</param>
/// <param name="Penalty">Наказателно време в минути (само ICPC).</param>
public record RankingRow(int Rank, RankingParticipant Participant, int Score, int Penalty, IReadOnlyList<RankingCell> Cells);

public record RankingPage(
    int ContestId,
    string ContestTitle,
    ScoringType ScoringType,
    ContestStatus Status,
    IReadOnlyList<RankingProblem> Problems,
    IReadOnlyList<RankingRow> Rows);
