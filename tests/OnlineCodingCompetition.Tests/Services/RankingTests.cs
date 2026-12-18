namespace OnlineCodingCompetition.Tests.Services;

using OnlineCodingCompetition.Data.Enums;
using OnlineCodingCompetition.Services.Ranking;
using OnlineCodingCompetition.Tests.Infrastructure;

public class RankingTests : IDisposable
{
    private static readonly DateTime Start = new(2027, 3, 10, 9, 0, 0, DateTimeKind.Utc);
    private static readonly RankingProblem A = new(1, "A", "Първа", 100);
    private static readonly RankingProblem B = new(2, "B", "Втора", 100);

    private readonly TestDatabase db = new();

    public void Dispose() => this.db.Dispose();

    [Fact]
    public void Ioi_UsesBestPointsPerProblem_AndSharesRankOnTies()
    {
        var input = Input(
            new[] { Person("u1", "Анна"), Person("u2", "Борис"), Person("u3", "Вера") },
            Sub("u1", 1, 10, SubmissionStatus.WrongAnswer, 40),
            Sub("u1", 1, 20, SubmissionStatus.Accepted, 100),
            Sub("u1", 1, 30, SubmissionStatus.WrongAnswer, 10),
            Sub("u2", 1, 15, SubmissionStatus.Accepted, 100),
            Sub("u2", 2, 50, SubmissionStatus.WrongAnswer, 30),
            Sub("u3", 2, 40, SubmissionStatus.WrongAnswer, 30),
            Sub("u3", 1, 45, SubmissionStatus.Accepted, 100));

        var rows = new IoiScoringStrategy().Rank(input);

        Assert.Equal(new[] { "Борис", "Вера", "Анна" }, rows.Select(r => r.Participant.Name));
        Assert.Equal(new[] { 130, 130, 100 }, rows.Select(r => r.Score));
        Assert.Equal(new[] { 1, 1, 3 }, rows.Select(r => r.Rank));
        var anna = rows.Single(r => r.Participant.Name == "Анна");
        Assert.Equal(3, anna.Cells[0].Attempts);
        Assert.True(anna.Cells[0].Solved);
        Assert.Null(anna.Cells[1].Points);
    }

    [Fact]
    public void Icpc_RanksBySolvedThenPenalty_AndIgnoresCompilationErrors()
    {
        var input = Input(
            new[] { Person("u1", "Анна"), Person("u2", "Борис"), Person("u3", "Вера") },
            // Анна: A в 30-ата минута след 1 грешен опит и 1 грешка при компилиране -> 30 + 20 = 50
            Sub("u1", 1, 10, SubmissionStatus.WrongAnswer, 40),
            Sub("u1", 1, 20, SubmissionStatus.CompilationError, 0),
            Sub("u1", 1, 30, SubmissionStatus.Accepted, 100),
            // Борис: A в 40-ата минута -> 40; B не е решена
            Sub("u2", 1, 40, SubmissionStatus.Accepted, 100),
            Sub("u2", 2, 50, SubmissionStatus.TimeLimitExceeded, 60),
            // Вера: A (60) и B (90) -> 2 решени, 150
            Sub("u3", 1, 60, SubmissionStatus.Accepted, 100),
            Sub("u3", 2, 90, SubmissionStatus.Accepted, 100));

        var rows = new IcpcScoringStrategy().Rank(input);

        Assert.Equal(new[] { "Вера", "Борис", "Анна" }, rows.Select(r => r.Participant.Name));
        Assert.Equal(new[] { 2, 1, 1 }, rows.Select(r => r.Score));
        Assert.Equal(new[] { 150, 40, 50 }, rows.Select(r => r.Penalty));
        Assert.Equal(new[] { 1, 2, 3 }, rows.Select(r => r.Rank));
        var anna = rows.Single(r => r.Participant.Name == "Анна");
        Assert.Equal(30, anna.Cells[0].SolvedAtMinute);
        Assert.Equal(3, anna.Cells[0].Attempts);
        var boris = rows.Single(r => r.Participant.Name == "Борис");
        Assert.False(boris.Cells[1].Solved);
        Assert.Equal(1, boris.Cells[1].Attempts);
    }

    [Fact]
    public void Icpc_EqualSolvedAndPenalty_ShareRank()
    {
        var input = Input(
            new[] { Person("u1", "Анна"), Person("u2", "Борис") },
            Sub("u1", 1, 30, SubmissionStatus.Accepted, 100),
            Sub("u2", 1, 30, SubmissionStatus.Accepted, 100));

        var rows = new IcpcScoringStrategy().Rank(input);

        Assert.All(rows, r => Assert.Equal(1, r.Rank));
    }

    [Fact]
    public void Factory_ReturnsStrategyForScoringType()
    {
        var factory = new ScoringStrategyFactory(new IScoringStrategy[] { new IoiScoringStrategy(), new IcpcScoringStrategy() });

        Assert.IsType<IoiScoringStrategy>(factory.Get(ScoringType.Ioi));
        Assert.IsType<IcpcScoringStrategy>(factory.Get(ScoringType.Icpc));
    }

    [Fact]
    public async Task RankingService_CountsOnlyParticipantsSubmissionsDuringContest()
    {
        var organizer = this.db.AddUser(null);
        var contest = this.db.AddContest(organizer, start: TestDatabase.Now.AddHours(-5), duration: TimeSpan.FromHours(4));
        var problem = this.db.AddProblem(contest, 50, 50);
        var student = this.db.AddUser(firstName: "Ученик");
        var disqualified = this.db.AddUser(firstName: "Дисквалифициран");
        var outsider = this.db.AddUser(firstName: "Външен");
        this.db.Register(contest, student);
        this.db.Register(contest, disqualified, disqualified: true);

        this.db.AddJudgedSubmission(problem, student, contest.StartTime.AddMinutes(10), SubmissionStatus.WrongAnswer, 50);
        this.db.AddJudgedSubmission(problem, student, contest.EndTime.AddMinutes(10), SubmissionStatus.Accepted, 100); // след края
        this.db.AddJudgedSubmission(problem, disqualified, contest.StartTime.AddMinutes(10), SubmissionStatus.Accepted, 100);
        this.db.AddJudgedSubmission(problem, outsider, contest.StartTime.AddMinutes(10), SubmissionStatus.Accepted, 100);

        var service = new RankingService(
            this.db.Context,
            new FakeClock(TestDatabase.Now),
            new ScoringStrategyFactory(new IScoringStrategy[] { new IoiScoringStrategy(), new IcpcScoringStrategy() }));

        var result = await service.GetRankingAsync(contest.Id, null, false);

        var row = Assert.Single(result.Value!.Rows);
        Assert.Equal(student.Id, row.Participant.UserId);
        Assert.Equal(50, row.Score);
    }

    private static RankingParticipant Person(string id, string name) => new(id, name, null, 10);

    private static RankingSubmission Sub(string userId, int problemId, int minute, SubmissionStatus status, int points) =>
        new(userId, problemId, Start.AddMinutes(minute), status, points);

    private static RankingInput Input(RankingParticipant[] participants, params RankingSubmission[] submissions) =>
        new(Start, new[] { A, B }, participants, submissions);
}
