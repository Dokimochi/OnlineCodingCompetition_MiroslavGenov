namespace OnlineCodingCompetition.Web.Tests;

using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OnlineCodingCompetition.Data;
using OnlineCodingCompetition.Data.Seeding;

public class SecurityAndErrorPagesTests : IClassFixture<TestWebApplicationFactory>
{
    private readonly TestWebApplicationFactory factory;

    public SecurityAndErrorPagesTests(TestWebApplicationFactory factory)
    {
        this.factory = factory;
    }

    [Fact]
    public async Task HomePage_ShowsSeededContests()
    {
        var html = await this.factory.CreateHttpsClient().GetStringAsync("/");

        Assert.Contains("Състезания по програмиране за ученици", html);
        Assert.Contains(DemoContestsSeeder.PracticeTitle, html);
    }

    [Fact]
    public async Task UnknownPage_ShowsCustomNotFoundPage()
    {
        var response = await this.factory.CreateHttpsClient().GetAsync("/no/such/page");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Contains("Страницата не е намерена", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task ContestantOpeningAdminPage_SeesCustomForbiddenPage()
    {
        var client = this.factory.CreateHttpsClient();
        await client.LoginAsync(DemoAccounts.ContestantEmail);

        var response = await client.GetAsync("/Admin/Users");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Contains("Нямате достъп", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task AnonymousUser_IsRedirectedToLoginForManagement()
    {
        var client = this.factory.CreateHttpsClient(allowAutoRedirect: false);

        var response = await client.GetAsync("/Manage");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("/Identity/Account/Login", response.Headers.Location!.OriginalString);
    }

    [Fact]
    public async Task PostWithoutAntiForgeryToken_IsRejected()
    {
        var client = this.factory.CreateHttpsClient(allowAutoRedirect: false);
        await client.LoginAsync(DemoAccounts.OrganizerEmail);

        var response = await client.PostAsync("/Manage/Delete/1", new FormUrlEncodedContent(new Dictionary<string, string>()));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task ProblemStatement_WithScriptTag_IsRenderedAsText()
    {
        var problemId = await this.CreateProblemWithStatementAsync("Опасно <script>alert('xss')</script> условие");
        var client = this.factory.CreateHttpsClient();
        await client.LoginAsync(DemoAccounts.OrganizerEmail);

        var html = await client.GetStringAsync($"/Problems/Details/{problemId}");

        Assert.DoesNotContain("<script>alert('xss')</script>", html);
        Assert.Contains("&lt;script&gt;", html);
    }

    [Fact]
    public async Task SqlInjectionInSourceCode_IsStoredAsPlainText()
    {
        const string code = "'; DROP TABLE Contests; --";
        var client = this.factory.CreateHttpsClient(allowAutoRedirect: false);
        await client.LoginAsync(DemoAccounts.SecondContestantEmail);
        var problemId = await this.FindProblemIdAsync("Най-голям общ делител");

        var response = await client.PostFormAsync($"/Problems/Details/{problemId}", "/Problems/Submit", new Dictionary<string, string>
        {
            ["Form.ProblemId"] = problemId.ToString(),
            ["Form.LanguageId"] = "4",
            ["Form.SourceCode"] = code,
        });

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        using var scope = this.factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        Assert.True(await db.Contests.AnyAsync());
        Assert.True(await db.Submissions.AnyAsync(s => s.SourceCode == code));
    }

    private async Task<int> FindProblemIdAsync(string title)
    {
        using var scope = this.factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await db.Problems.Where(p => p.Title == title).Select(p => p.Id).SingleAsync();
    }

    private async Task<int> CreateProblemWithStatementAsync(string statement)
    {
        using var scope = this.factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var contest = await db.Contests.FirstAsync(c => c.Title == DemoContestsSeeder.PracticeTitle);
        var problem = new OnlineCodingCompetition.Data.Entities.Problem
        {
            ContestId = contest.Id,
            Title = "XSS проверка",
            Statement = statement,
            OrderIndex = 99,
            TimeLimitMs = 1000,
            MemoryLimitMb = 256,
            CreatedOn = DateTime.UtcNow,
        };
        db.Problems.Add(problem);
        await db.SaveChangesAsync();
        return problem.Id;
    }
}
