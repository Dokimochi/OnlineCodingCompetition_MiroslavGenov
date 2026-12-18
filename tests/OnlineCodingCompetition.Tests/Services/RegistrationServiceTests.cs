namespace OnlineCodingCompetition.Tests.Services;

using Microsoft.EntityFrameworkCore;
using OnlineCodingCompetition.Services.Common;
using OnlineCodingCompetition.Services.Contests;
using OnlineCodingCompetition.Tests.Infrastructure;

public class RegistrationServiceTests : IDisposable
{
    private readonly TestDatabase db = new();

    public void Dispose() => this.db.Dispose();

    [Fact]
    public async Task Register_InRegistrationPeriod_AddsParticipantWithGradeAndNotification()
    {
        var organizer = this.db.AddUser(null);
        var student = this.db.AddUser(11);
        var contest = this.db.AddContest(organizer, start: TestDatabase.Now.AddDays(2));

        var result = await this.Service().RegisterAsync(contest.Id, student.Id);

        Assert.True(result.Succeeded);
        using var check = this.db.CreateContext();
        var participant = await check.ContestParticipants.SingleAsync();
        Assert.Equal(student.Id, participant.UserId);
        Assert.Equal((byte)11, participant.Grade);
        Assert.Equal(TestDatabase.Now, participant.RegisteredOn);
        Assert.Equal(1, await check.Notifications.CountAsync(n => n.UserId == student.Id));
    }

    [Fact]
    public async Task Register_BeforeRegistrationStarts_IsRejected()
    {
        var organizer = this.db.AddUser(null);
        var contest = this.db.AddContest(organizer, start: TestDatabase.Now.AddDays(30));

        var result = await this.Service().RegisterAsync(contest.Id, this.db.AddUser().Id);

        AssertInvalid(result, "Записването още не е започнало.");
    }

    [Fact]
    public async Task Register_AfterRegistrationEnds_IsRejected()
    {
        var organizer = this.db.AddUser(null);
        var contest = this.db.AddContest(organizer); // вече тече

        var result = await this.Service().RegisterAsync(contest.Id, this.db.AddUser().Id);

        AssertInvalid(result, "Записването е приключило.");
    }

    [Theory]
    [InlineData((byte)7)]
    [InlineData((byte)12)]
    public async Task Register_GradeOutsideRange_IsRejected(byte grade)
    {
        var organizer = this.db.AddUser(null);
        var contest = this.db.AddContest(organizer, start: TestDatabase.Now.AddDays(2), minGrade: 8, maxGrade: 11);

        var result = await this.Service().RegisterAsync(contest.Id, this.db.AddUser(grade).Id);

        AssertInvalid(result, "Състезанието е за ученици от 8 до 11 клас.");
    }

    [Fact]
    public async Task Register_WithoutGradeWhenContestHasGrades_AsksForGrade()
    {
        var organizer = this.db.AddUser(null);
        var contest = this.db.AddContest(organizer, start: TestDatabase.Now.AddDays(2), minGrade: 8, maxGrade: 12);

        var result = await this.Service().RegisterAsync(contest.Id, this.db.AddUser(null).Id);

        AssertInvalid(result, "Попълнете класа си в профила, за да се запишете.");
    }

    [Fact]
    public async Task Register_Twice_IsRejected()
    {
        var organizer = this.db.AddUser(null);
        var student = this.db.AddUser();
        var contest = this.db.AddContest(organizer, start: TestDatabase.Now.AddDays(2));
        await this.Service().RegisterAsync(contest.Id, student.Id);

        var result = await this.Service().RegisterAsync(contest.Id, student.Id);

        AssertInvalid(result, "Вече сте записани за това състезание.");
    }

    [Fact]
    public async Task Register_WhenFull_IsRejected()
    {
        var organizer = this.db.AddUser(null);
        var contest = this.db.AddContest(organizer, start: TestDatabase.Now.AddDays(2), maxParticipants: 1);
        await this.Service().RegisterAsync(contest.Id, this.db.AddUser().Id);

        var result = await this.Service().RegisterAsync(contest.Id, this.db.AddUser().Id);

        AssertInvalid(result, "Няма свободни места.");
    }

    [Fact]
    public async Task Register_UnpublishedContest_IsRejected()
    {
        var organizer = this.db.AddUser(null);
        var contest = this.db.AddContest(organizer, start: TestDatabase.Now.AddDays(2), published: false);

        var result = await this.Service().RegisterAsync(contest.Id, this.db.AddUser().Id);

        AssertInvalid(result, "Състезанието не е публикувано.");
    }

    [Fact]
    public async Task Register_MissingContest_ReturnsNotFound()
    {
        var result = await this.Service().RegisterAsync(999, this.db.AddUser().Id);

        Assert.Equal(ServiceErrorKind.NotFound, result.ErrorKind);
    }

    private static void AssertInvalid(ServiceResult result, string error)
    {
        Assert.Equal(ServiceErrorKind.Validation, result.ErrorKind);
        Assert.Equal(error, result.Error);
    }

    private RegistrationService Service() => new(this.db.Context, new FakeClock(TestDatabase.Now));
}
