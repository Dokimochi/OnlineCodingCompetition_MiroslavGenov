namespace OnlineCodingCompetition.Web.Tests;

using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OnlineCodingCompetition.Data;
using OnlineCodingCompetition.Data.Seeding;

/// <summary>Основният работен процес: участник изпраща решение, то се проверява автоматично и влиза в класирането.</summary>
public class MainWorkflowTests : IClassFixture<TestWebApplicationFactory>
{
    private readonly TestWebApplicationFactory factory;

    public MainWorkflowTests(TestWebApplicationFactory factory)
    {
        this.factory = factory;
    }

    [Fact]
    public async Task Contestant_SubmitsSolution_ItIsJudgedAndAppearsInRanking()
    {
        var client = this.factory.CreateHttpsClient(allowAutoRedirect: false);
        await client.LoginAsync(DemoAccounts.ContestantEmail);

        var (contestId, problemId) = await this.FindPracticeProblemAsync("Сбор на две числа");

        var contestPage = await client.GetStringAsync($"/Contests/Details/{contestId}");
        Assert.Contains("Записани сте за това състезание.", contestPage);

        var submit = await client.PostFormAsync($"/Problems/Details/{problemId}", "/Problems/Submit", new Dictionary<string, string>
        {
            ["Form.ProblemId"] = problemId.ToString(),
            ["Form.LanguageId"] = "2", // C#: компилира се с вградения компилатор, без външни програми
            ["Form.SourceCode"] = "var p = Console.ReadLine()!.Split(' ').Select(long.Parse).ToArray();\nConsole.WriteLine(p[0] + p[1]);",
        });
        Assert.Equal(HttpStatusCode.Redirect, submit.StatusCode);
        var submissionUrl = submit.Headers.Location!.OriginalString;
        Assert.StartsWith("/Submissions/Details/", submissionUrl);

        var status = await WaitForJudgingAsync(client, submissionUrl.Replace("Details", "Status"));
        Assert.Equal("Accepted", status.GetProperty("status").GetString());
        Assert.Equal(100, status.GetProperty("points").GetInt32());

        var details = await client.GetStringAsync(submissionUrl);
        Assert.Contains("Прието", details);

        var ranking = await client.GetStringAsync($"/Contests/Ranking/{contestId}");
        Assert.Contains("Иван Димитров", ranking);
    }

    [Fact]
    public async Task Contestant_NotRegistered_CannotOpenProblemsOfRunningContest()
    {
        var client = this.factory.CreateHttpsClient(allowAutoRedirect: false);
        await client.LoginAsync(DemoAccounts.ThirdContestantEmail); // Петър не е записан за тренировъчното състезание

        var (_, problemId) = await this.FindPracticeProblemAsync("Сбор на две числа");
        var response = await client.GetAsync($"/Problems/Details/{problemId}");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/Contests", response.Headers.Location!.OriginalString);
    }

    [Fact]
    public async Task Organizer_CreatesContestAndProblem()
    {
        var client = this.factory.CreateHttpsClient(allowAutoRedirect: false);
        await client.LoginAsync(DemoAccounts.OrganizerEmail);

        var created = await client.PostFormAsync("/Manage/Create", "/Manage/Create", new Dictionary<string, string>
        {
            ["Title"] = "Интеграционно състезание",
            ["Description"] = "Създадено от теста.",
            ["RegistrationStart"] = "2030-01-01T09:00",
            ["RegistrationEnd"] = "2030-01-05T09:00",
            ["StartTime"] = "2030-01-06T09:00",
            ["EndTime"] = "2030-01-06T13:00",
            ["ScoringType"] = "Ioi",
            ["IsPublished"] = "true",
        });
        Assert.Equal(HttpStatusCode.Redirect, created.StatusCode);
        var contestUrl = created.Headers.Location!.OriginalString;
        var contestId = int.Parse(contestUrl.Split('/').Last());

        var problem = await client.PostFormAsync($"/Manage/CreateProblem?contestId={contestId}", "/Manage/CreateProblem", new Dictionary<string, string>
        {
            ["ContestId"] = contestId.ToString(),
            ["Title"] = "Нова задача",
            ["Statement"] = "Изведете 42.",
            ["TimeLimitMs"] = "1000",
            ["MemoryLimitMb"] = "256",
            ["CheckerType"] = "Tokens",
        });
        Assert.Equal(HttpStatusCode.Redirect, problem.StatusCode);
        Assert.StartsWith("/Manage/Tests/", problem.Headers.Location!.OriginalString);

        var manage = await client.GetStringAsync(contestUrl);
        Assert.Contains("Нова задача", manage);
    }

    private static async Task<JsonElement> WaitForJudgingAsync(HttpClient client, string statusUrl)
    {
        var deadline = DateTime.UtcNow.AddSeconds(60);
        while (DateTime.UtcNow < deadline)
        {
            var json = JsonDocument.Parse(await client.GetStringAsync(statusUrl)).RootElement;
            if (json.GetProperty("isFinal").GetBoolean())
            {
                return json;
            }

            await Task.Delay(200);
        }

        throw new TimeoutException("Решението не беше проверено за 60 секунди.");
    }

    private async Task<(int ContestId, int ProblemId)> FindPracticeProblemAsync(string title)
    {
        using var scope = this.factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var problem = await db.Problems.SingleAsync(p => p.Title == title && p.Contest.Title == DemoContestsSeeder.PracticeTitle);
        return (problem.ContestId, problem.Id);
    }
}
