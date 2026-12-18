namespace OnlineCodingCompetition.Tests.Services;

using Microsoft.EntityFrameworkCore;
using OnlineCodingCompetition.Data.Enums;
using OnlineCodingCompetition.Services.Common;
using OnlineCodingCompetition.Services.Contests;
using OnlineCodingCompetition.Tests.Infrastructure;

public class ContestsServiceTests : IDisposable
{
    private readonly TestDatabase db = new();

    public void Dispose() => this.db.Dispose();

    [Fact]
    public async Task Create_ValidInput_SavesContestWithCreator()
    {
        var organizer = this.db.AddUser(null);

        var result = await this.Service().CreateAsync(ValidInput(), organizer.Id);

        Assert.True(result.Succeeded);
        var saved = await this.db.CreateContext().Contests.SingleAsync();
        Assert.Equal("Пролетно състезание", saved.Title);
        Assert.Equal(organizer.Id, saved.CreatorId);
    }

    [Fact]
    public async Task Create_RegistrationEndingAfterStart_IsInvalid()
    {
        var input = ValidInput();
        input.RegistrationEnd = input.StartTime.AddHours(1);

        var result = await this.Service().CreateAsync(input, this.db.AddUser(null).Id);

        Assert.Equal("Записването трябва да приключи преди старта на състезанието.", result.Error);
    }

    [Fact]
    public async Task Create_EndBeforeStart_IsInvalid()
    {
        var input = ValidInput();
        input.EndTime = input.StartTime;

        var result = await this.Service().CreateAsync(input, this.db.AddUser(null).Id);

        Assert.Equal("Краят на състезанието трябва да е след началото му.", result.Error);
    }

    [Fact]
    public async Task Create_MinGradeAboveMaxGrade_IsInvalid()
    {
        var input = ValidInput();
        input.MinGrade = 11;
        input.MaxGrade = 9;

        var result = await this.Service().CreateAsync(input, this.db.AddUser(null).Id);

        Assert.Equal("Най-ниският клас не може да е по-голям от най-високия.", result.Error);
    }

    [Fact]
    public async Task Update_ByAnotherOrganizer_IsForbidden()
    {
        var owner = this.db.AddUser(null);
        var contest = this.db.AddContest(owner);

        var result = await this.Service().UpdateAsync(contest.Id, ValidInput(), this.db.AddUser(null).Id, isAdmin: false);

        Assert.Equal(ServiceErrorKind.Forbidden, result.ErrorKind);
    }

    [Fact]
    public async Task Update_ByAdministrator_IsAllowed()
    {
        var contest = this.db.AddContest(this.db.AddUser(null));

        var result = await this.Service().UpdateAsync(contest.Id, ValidInput(), this.db.AddUser(null).Id, isAdmin: true);

        Assert.True(result.Succeeded);
    }

    [Fact]
    public async Task Delete_ContestWithSubmissions_IsRejected()
    {
        var owner = this.db.AddUser(null);
        var contest = this.db.AddContest(owner);
        var problem = this.db.AddProblem(contest);
        this.db.AddJudgedSubmission(problem, this.db.AddUser(), TestDatabase.Now, SubmissionStatus.Accepted, 100);

        var result = await this.Service().DeleteAsync(contest.Id, owner.Id, false);

        Assert.Equal(ServiceErrorKind.Validation, result.ErrorKind);
        Assert.Equal(1, await this.db.CreateContext().Contests.CountAsync());
    }

    [Fact]
    public async Task Delete_ContestWithoutSubmissions_RemovesProblemsAndTests()
    {
        var owner = this.db.AddUser(null);
        var contest = this.db.AddContest(owner, start: TestDatabase.Now.AddDays(5));
        this.db.AddProblem(contest);

        var result = await this.Service().DeleteAsync(contest.Id, owner.Id, false);

        Assert.True(result.Succeeded);
        using var check = this.db.CreateContext();
        Assert.Equal(0, await check.Problems.CountAsync());
        Assert.Equal(0, await check.TestCases.CountAsync());
    }

    [Fact]
    public async Task GetDetails_BeforeStart_HidesProblems()
    {
        var owner = this.db.AddUser(null);
        var student = this.db.AddUser();
        var contest = this.db.AddContest(owner, start: TestDatabase.Now.AddDays(2));
        this.db.AddProblem(contest);

        var details = await this.Service().GetDetailsAsync(contest.Id, student.Id, false);

        Assert.NotNull(details);
        Assert.False(details!.ProblemsVisible);
        Assert.Empty(details.Problems);
        Assert.True(details.CanRegister);
    }

    [Fact]
    public async Task GetDetails_RunningAndRegistered_ShowsProblemsWithBestPoints()
    {
        var owner = this.db.AddUser(null);
        var student = this.db.AddUser();
        var contest = this.db.AddContest(owner);
        this.db.Register(contest, student);
        var problem = this.db.AddProblem(contest, 40, 60);
        this.db.AddJudgedSubmission(problem, student, TestDatabase.Now.AddMinutes(-30), SubmissionStatus.WrongAnswer, 40);
        this.db.AddJudgedSubmission(problem, student, TestDatabase.Now.AddMinutes(-20), SubmissionStatus.WrongAnswer, 0);

        var details = await this.Service().GetDetailsAsync(contest.Id, student.Id, false);

        Assert.True(details!.IsRegistered);
        var summary = Assert.Single(details.Problems);
        Assert.Equal("A", summary.Label);
        Assert.Equal(100, summary.MaxPoints);
        Assert.Equal(40, summary.MyBestPoints);
    }

    [Fact]
    public async Task GetDetails_UnpublishedForContestant_ReturnsNull()
    {
        var contest = this.db.AddContest(this.db.AddUser(null), published: false);

        Assert.Null(await this.Service().GetDetailsAsync(contest.Id, this.db.AddUser().Id, false));
    }

    private static ContestInput ValidInput()
    {
        var start = TestDatabase.Now.AddDays(10);
        return new ContestInput
        {
            Title = "Пролетно състезание",
            Description = "Три задачи",
            RegistrationStart = TestDatabase.Now,
            RegistrationEnd = start.AddDays(-1),
            StartTime = start,
            EndTime = start.AddHours(3),
            ScoringType = ScoringType.Ioi,
            IsPublished = true,
        };
    }

    private ContestsService Service() => new(this.db.Context, new FakeClock(TestDatabase.Now));
}
