namespace OnlineCodingCompetition.Tests.Infrastructure;

using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using OnlineCodingCompetition.Data;
using OnlineCodingCompetition.Data.Entities;
using OnlineCodingCompetition.Data.Enums;

/// <summary>
/// База SQLite в паметта със същия модел (връзки, ограничения, начални данни), каквито са в SQL Server.
/// Помощните методи създават потребители, състезания и задачи с разумни стойности.
/// </summary>
public sealed class TestDatabase : IDisposable
{
    public static readonly DateTime Now = new(2027, 3, 10, 12, 0, 0, DateTimeKind.Utc);

    private readonly SqliteConnection connection;
    private int counter;

    public TestDatabase()
    {
        this.connection = new SqliteConnection("DataSource=:memory:");
        this.connection.Open();
        this.Context = this.CreateContext();
        this.Context.Database.EnsureCreated();
    }

    public ApplicationDbContext Context { get; }

    /// <summary>Нов контекст към същата база, за да се провери какво наистина е записано.</summary>
    public ApplicationDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(this.connection).Options);

    public ApplicationUser AddUser(byte? grade = 10, string? firstName = null)
    {
        var n = ++this.counter;
        var user = new ApplicationUser
        {
            UserName = $"user{n}@example.com",
            Email = $"user{n}@example.com",
            FirstName = firstName ?? $"Име{n}",
            LastName = $"Фамилия{n}",
            Grade = grade,
            CreatedOn = Now,
        };
        this.Context.Users.Add(user);
        this.Context.SaveChanges();
        return user;
    }

    /// <summary>Състезание, което по подразбиране тече в момента Now.</summary>
    public Contest AddContest(
        ApplicationUser creator,
        DateTime? start = null,
        TimeSpan? duration = null,
        ScoringType scoring = ScoringType.Ioi,
        bool published = true,
        byte? minGrade = null,
        byte? maxGrade = null,
        int? maxParticipants = null)
    {
        var startTime = start ?? Now.AddHours(-1);
        var contest = new Contest
        {
            Title = $"Състезание {++this.counter}",
            Description = "Описание",
            RegistrationStart = startTime.AddDays(-10),
            RegistrationEnd = startTime.AddHours(-1),
            StartTime = startTime,
            EndTime = startTime + (duration ?? TimeSpan.FromHours(4)),
            ScoringType = scoring,
            IsPublished = published,
            MinGrade = minGrade,
            MaxGrade = maxGrade,
            MaxParticipants = maxParticipants,
            CreatorId = creator.Id,
            CreatedOn = startTime.AddDays(-20),
        };
        this.Context.Contests.Add(contest);
        this.Context.SaveChanges();
        return contest;
    }

    /// <summary>Задача с тестове: примерен за 0 т. и по един тест за всяка подадена стойност точки.</summary>
    public Problem AddProblem(Contest contest, params int[] testPoints)
    {
        var problem = new Problem
        {
            ContestId = contest.Id,
            Title = $"Задача {++this.counter}",
            Statement = "Изведете сбора на A и B.",
            OrderIndex = this.Context.Problems.Count(p => p.ContestId == contest.Id) + 1,
            TimeLimitMs = 2000,
            MemoryLimitMb = 256,
            CheckerType = CheckerType.Tokens,
            CreatedOn = Now,
        };

        problem.TestCases.Add(new TestCase { OrderIndex = 1, Input = "1 2", ExpectedOutput = "3", Points = 0, IsSample = true });
        var points = testPoints.Length == 0 ? new[] { 50, 50 } : testPoints;
        var inputs = new[] { ("10 20", "30"), ("-5 5", "0"), ("100 1", "101"), ("7 8", "15") };
        for (var i = 0; i < points.Length; i++)
        {
            var (input, output) = inputs[i % inputs.Length];
            problem.TestCases.Add(new TestCase { OrderIndex = i + 2, Input = input, ExpectedOutput = output, Points = points[i] });
        }

        this.Context.Problems.Add(problem);
        this.Context.SaveChanges();
        return problem;
    }

    public void Register(Contest contest, ApplicationUser user, bool disqualified = false)
    {
        this.Context.ContestParticipants.Add(new ContestParticipant
        {
            ContestId = contest.Id,
            UserId = user.Id,
            Grade = user.Grade,
            RegisteredOn = contest.RegistrationStart,
            IsDisqualified = disqualified,
        });
        this.Context.SaveChanges();
    }

    public Submission AddJudgedSubmission(Problem problem, ApplicationUser user, DateTime submittedOn, SubmissionStatus status, int points)
    {
        var submission = new Submission
        {
            ProblemId = problem.Id,
            UserId = user.Id,
            ProgrammingLanguageId = 4,
            SourceCode = "print(1)",
            SubmittedOn = submittedOn,
            Status = status,
            Points = points,
            JudgedOn = submittedOn.AddSeconds(2),
        };
        this.Context.Submissions.Add(submission);
        this.Context.SaveChanges();
        return submission;
    }

    public void Dispose()
    {
        this.Context.Dispose();
        this.connection.Dispose();
    }
}
