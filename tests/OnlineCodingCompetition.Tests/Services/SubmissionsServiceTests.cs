namespace OnlineCodingCompetition.Tests.Services;

using Microsoft.EntityFrameworkCore;
using OnlineCodingCompetition.Data.Enums;
using OnlineCodingCompetition.Services.Common;
using OnlineCodingCompetition.Services.Submissions;
using OnlineCodingCompetition.Tests.Infrastructure;

public class SubmissionsServiceTests : IDisposable
{
    private const int Python = 4;
    private readonly TestDatabase db = new();
    private readonly FakeClock clock = new(TestDatabase.Now);

    public void Dispose() => this.db.Dispose();

    [Fact]
    public async Task Submit_RegisteredDuringContest_IsQueued()
    {
        var (problem, student) = this.RunningContestWithStudent();

        var result = await this.Service().SubmitAsync(problem.Id, Python, "print(3)", student.Id, false);

        Assert.True(result.Succeeded);
        var saved = await this.db.CreateContext().Submissions.SingleAsync();
        Assert.Equal(SubmissionStatus.Queued, saved.Status);
        Assert.Equal(TestDatabase.Now, saved.SubmittedOn);
        Assert.Null(saved.Points);
    }

    [Fact]
    public async Task Submit_NotRegistered_IsForbidden()
    {
        var (problem, _) = this.RunningContestWithStudent();

        var result = await this.Service().SubmitAsync(problem.Id, Python, "print(3)", this.db.AddUser().Id, false);

        Assert.Equal(ServiceErrorKind.Forbidden, result.ErrorKind);
    }

    [Fact]
    public async Task Submit_BeforeStart_IsForbidden()
    {
        var organizer = this.db.AddUser(null);
        var student = this.db.AddUser();
        var contest = this.db.AddContest(organizer, start: TestDatabase.Now.AddDays(1));
        this.db.Register(contest, student);
        var problem = this.db.AddProblem(contest);

        var result = await this.Service().SubmitAsync(problem.Id, Python, "print(3)", student.Id, false);

        Assert.Equal(ServiceErrorKind.Forbidden, result.ErrorKind);
        Assert.Equal("Задачите ще се видят при старта на състезанието.", result.Error);
    }

    [Fact]
    public async Task Submit_Disqualified_IsForbidden()
    {
        var organizer = this.db.AddUser(null);
        var student = this.db.AddUser();
        var contest = this.db.AddContest(organizer);
        this.db.Register(contest, student, disqualified: true);
        var problem = this.db.AddProblem(contest);

        var result = await this.Service().SubmitAsync(problem.Id, Python, "print(3)", student.Id, false);

        Assert.Equal(ServiceErrorKind.Forbidden, result.ErrorKind);
    }

    [Fact]
    public async Task Submit_AfterContestEnds_IsAllowedAsPractice()
    {
        var organizer = this.db.AddUser(null);
        var contest = this.db.AddContest(organizer, start: TestDatabase.Now.AddDays(-2));
        var problem = this.db.AddProblem(contest);

        var result = await this.Service().SubmitAsync(problem.Id, Python, "print(3)", this.db.AddUser().Id, false);

        Assert.True(result.Succeeded);
    }

    [Fact]
    public async Task Submit_OrganizerBeforeStart_IsAllowedForTesting()
    {
        var organizer = this.db.AddUser(null);
        var contest = this.db.AddContest(organizer, start: TestDatabase.Now.AddDays(1));
        var problem = this.db.AddProblem(contest);

        var result = await this.Service().SubmitAsync(problem.Id, Python, "print(3)", organizer.Id, false);

        Assert.True(result.Succeeded);
    }

    [Fact]
    public async Task Submit_DisabledLanguage_IsInvalid()
    {
        var (problem, student) = this.RunningContestWithStudent();
        var language = await this.db.Context.ProgrammingLanguages.FindAsync(Python);
        language!.IsEnabled = false;
        await this.db.Context.SaveChangesAsync();

        var result = await this.Service().SubmitAsync(problem.Id, Python, "print(3)", student.Id, false);

        Assert.Equal(ServiceErrorKind.Validation, result.ErrorKind);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Submit_EmptyCode_IsInvalid(string code)
    {
        var (problem, student) = this.RunningContestWithStudent();

        var result = await this.Service().SubmitAsync(problem.Id, Python, code, student.Id, false);

        Assert.Equal("Въведете кода на решението.", result.Error);
    }

    [Fact]
    public async Task Submit_TooSoonAfterPrevious_IsInvalid()
    {
        var (problem, student) = this.RunningContestWithStudent();
        await this.Service().SubmitAsync(problem.Id, Python, "print(3)", student.Id, false);
        this.clock.UtcNow = TestDatabase.Now.AddSeconds(2);

        var result = await this.Service().SubmitAsync(problem.Id, Python, "print(3)", student.Id, false);

        Assert.Equal("Изчакайте няколко секунди преди следващото решение.", result.Error);
    }

    [Fact]
    public async Task GetDetails_OtherUsersSubmission_IsNotFound()
    {
        var (problem, student) = this.RunningContestWithStudent();
        var submission = this.db.AddJudgedSubmission(problem, student, TestDatabase.Now, SubmissionStatus.Accepted, 100);

        var result = await this.Service().GetDetailsAsync(submission.Id, this.db.AddUser().Id, false);

        Assert.Equal(ServiceErrorKind.NotFound, result.ErrorKind);
    }

    [Fact]
    public async Task Rejudge_ByOrganizer_ReturnsSubmissionToQueue()
    {
        var (problem, student) = this.RunningContestWithStudent();
        var submission = this.db.AddJudgedSubmission(problem, student, TestDatabase.Now, SubmissionStatus.WrongAnswer, 50);
        var organizerId = (await this.db.Context.Contests.SingleAsync()).CreatorId;

        var result = await this.Service().RejudgeAsync(submission.Id, organizerId, false);

        Assert.True(result.Succeeded);
        var saved = await this.db.CreateContext().Submissions.SingleAsync();
        Assert.Equal(SubmissionStatus.Queued, saved.Status);
        Assert.Null(saved.Points);
    }

    [Fact]
    public async Task Rejudge_ByContestant_IsForbidden()
    {
        var (problem, student) = this.RunningContestWithStudent();
        var submission = this.db.AddJudgedSubmission(problem, student, TestDatabase.Now, SubmissionStatus.WrongAnswer, 50);

        var result = await this.Service().RejudgeAsync(submission.Id, student.Id, false);

        Assert.Equal(ServiceErrorKind.Forbidden, result.ErrorKind);
    }

    private (OnlineCodingCompetition.Data.Entities.Problem Problem, OnlineCodingCompetition.Data.Entities.ApplicationUser Student) RunningContestWithStudent()
    {
        var organizer = this.db.AddUser(null);
        var student = this.db.AddUser();
        var contest = this.db.AddContest(organizer);
        this.db.Register(contest, student);
        return (this.db.AddProblem(contest), student);
    }

    private SubmissionsService Service() => new(this.db.Context, this.clock);
}
