namespace OnlineCodingCompetition.Services.Problems;

using Microsoft.EntityFrameworkCore;
using OnlineCodingCompetition.Data;
using OnlineCodingCompetition.Data.Entities;
using OnlineCodingCompetition.Services.Common;
using OnlineCodingCompetition.Services.Contests;
using OnlineCodingCompetition.Services.Submissions;

public class ProblemsService : IProblemsService
{
    private readonly ApplicationDbContext dbContext;
    private readonly IDateTimeProvider clock;
    private readonly ISubmissionsService submissions;

    public ProblemsService(ApplicationDbContext dbContext, IDateTimeProvider clock, ISubmissionsService submissions)
    {
        this.dbContext = dbContext;
        this.clock = clock;
        this.submissions = submissions;
    }

    public async Task<ServiceResult<ProblemPage>> GetPageAsync(int id, string? userId, bool isAdmin)
    {
        var problem = await this.dbContext.Problems
            .AsNoTracking()
            .Include(p => p.Contest)
            .Include(p => p.TestCases)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (problem == null)
        {
            return ServiceResult<ProblemPage>.NotFound("Задачата не е намерена.");
        }

        var contest = problem.Contest;
        var canManage = ContestsService.CanManage(contest, userId, isAdmin);
        if (!contest.IsPublished && !canManage)
        {
            return ServiceResult<ProblemPage>.NotFound("Задачата не е намерена.");
        }

        var access = await SubmissionRules.CheckAsync(this.dbContext, contest, userId, canManage, this.clock.UtcNow);
        if (!access.CanView)
        {
            return ServiceResult<ProblemPage>.Forbidden(access.Reason!);
        }

        var position = await this.dbContext.Problems.CountAsync(p => p.ContestId == contest.Id && p.OrderIndex < problem.OrderIndex);
        var tests = problem.TestCases.OrderBy(t => t.OrderIndex).ToList();

        return ServiceResult<ProblemPage>.Success(new ProblemPage
        {
            Id = problem.Id,
            ContestId = contest.Id,
            ContestTitle = contest.Title,
            ContestStatus = ContestStatusCalculator.Calculate(contest, this.clock.UtcNow),
            Label = ProblemLabels.ForPosition(position),
            Title = problem.Title,
            Statement = problem.Statement,
            TimeLimitMs = problem.TimeLimitMs,
            MemoryLimitMb = problem.MemoryLimitMb,
            CheckerType = problem.CheckerType,
            MaxPoints = tests.Sum(t => t.Points),
            Samples = tests.Where(t => t.IsSample).Select(t => new SampleTest(t.Input, t.ExpectedOutput)).ToList(),
            CanSubmit = access.CanSubmit,
            SubmitBlockedReason = access.CanSubmit ? null : access.Reason,
            IsPractice = access.IsPractice,
            CanManage = canManage,
            Languages = await this.dbContext.ProgrammingLanguages
                .AsNoTracking()
                .Where(l => l.IsEnabled)
                .OrderBy(l => l.Id)
                .Select(l => new LanguageOption(l.Id, l.Name))
                .ToListAsync(),
            MySubmissions = userId == null
                ? Array.Empty<SubmissionSummary>()
                : await this.submissions.GetForUserAsync(userId, problemId: id, take: 10),
        });
    }

    public async Task<ServiceResult<string>> GetContestTitleForManageAsync(int contestId, string userId, bool isAdmin)
    {
        var contest = await this.dbContext.Contests.AsNoTracking().FirstOrDefaultAsync(c => c.Id == contestId);
        if (contest == null)
        {
            return ServiceResult<string>.NotFound("Състезанието не е намерено.");
        }

        return ContestsService.CanManage(contest, userId, isAdmin)
            ? ServiceResult<string>.Success(contest.Title)
            : ServiceResult<string>.Forbidden();
    }

    public async Task<ServiceResult<int>> CreateAsync(int contestId, ProblemInput input, string userId, bool isAdmin)
    {
        var contest = await this.dbContext.Contests.FirstOrDefaultAsync(c => c.Id == contestId);
        if (contest == null)
        {
            return ServiceResult<int>.NotFound("Състезанието не е намерено.");
        }

        if (!ContestsService.CanManage(contest, userId, isAdmin))
        {
            return ServiceResult<int>.Forbidden();
        }

        var error = Validate(input);
        if (error != null)
        {
            return ServiceResult<int>.Invalid(error);
        }

        var nextIndex = (await this.dbContext.Problems.Where(p => p.ContestId == contestId).MaxAsync(p => (int?)p.OrderIndex) ?? 0) + 1;
        var problem = new Problem { ContestId = contestId, OrderIndex = nextIndex, CreatedOn = this.clock.UtcNow };
        Map(input, problem);

        this.dbContext.Problems.Add(problem);
        await this.dbContext.SaveChangesAsync();
        return ServiceResult<int>.Success(problem.Id);
    }

    public async Task<ServiceResult<ProblemEditData>> GetForEditAsync(int id, string userId, bool isAdmin)
    {
        var problem = await this.dbContext.Problems.AsNoTracking().Include(p => p.Contest).FirstOrDefaultAsync(p => p.Id == id);
        if (problem == null)
        {
            return ServiceResult<ProblemEditData>.NotFound("Задачата не е намерена.");
        }

        if (!ContestsService.CanManage(problem.Contest, userId, isAdmin))
        {
            return ServiceResult<ProblemEditData>.Forbidden();
        }

        return ServiceResult<ProblemEditData>.Success(new ProblemEditData(problem.ContestId, problem.Contest.Title, new ProblemInput
        {
            Title = problem.Title,
            Statement = problem.Statement,
            TimeLimitMs = problem.TimeLimitMs,
            MemoryLimitMb = problem.MemoryLimitMb,
            CheckerType = problem.CheckerType,
        }));
    }

    public async Task<ServiceResult> UpdateAsync(int id, ProblemInput input, string userId, bool isAdmin)
    {
        var problem = await this.dbContext.Problems.Include(p => p.Contest).FirstOrDefaultAsync(p => p.Id == id);
        if (problem == null)
        {
            return ServiceResult.NotFound("Задачата не е намерена.");
        }

        if (!ContestsService.CanManage(problem.Contest, userId, isAdmin))
        {
            return ServiceResult.Forbidden();
        }

        var error = Validate(input);
        if (error != null)
        {
            return ServiceResult.Invalid(error);
        }

        Map(input, problem);
        await this.dbContext.SaveChangesAsync();
        return ServiceResult.Success();
    }

    public async Task<ServiceResult<int>> DeleteAsync(int id, string userId, bool isAdmin)
    {
        var problem = await this.dbContext.Problems.Include(p => p.Contest).FirstOrDefaultAsync(p => p.Id == id);
        if (problem == null)
        {
            return ServiceResult<int>.NotFound("Задачата не е намерена.");
        }

        if (!ContestsService.CanManage(problem.Contest, userId, isAdmin))
        {
            return ServiceResult<int>.Forbidden();
        }

        if (await this.dbContext.Submissions.AnyAsync(s => s.ProblemId == id))
        {
            return ServiceResult<int>.Invalid("Задачата има изпратени решения и не може да се изтрие.");
        }

        this.dbContext.Problems.Remove(problem);
        await this.dbContext.SaveChangesAsync();
        return ServiceResult<int>.Success(problem.ContestId);
    }

    public async Task<ServiceResult<ProblemTestsPage>> GetTestsAsync(int problemId, string userId, bool isAdmin)
    {
        var problem = await this.dbContext.Problems
            .AsNoTracking()
            .Include(p => p.Contest)
            .Include(p => p.TestCases)
            .FirstOrDefaultAsync(p => p.Id == problemId);

        if (problem == null)
        {
            return ServiceResult<ProblemTestsPage>.NotFound("Задачата не е намерена.");
        }

        if (!ContestsService.CanManage(problem.Contest, userId, isAdmin))
        {
            return ServiceResult<ProblemTestsPage>.Forbidden();
        }

        var tests = problem.TestCases
            .OrderBy(t => t.OrderIndex)
            .Select(t => new TestCaseItem(t.Id, t.OrderIndex, t.Input, t.ExpectedOutput, t.Points, t.IsSample))
            .ToList();

        return ServiceResult<ProblemTestsPage>.Success(
            new ProblemTestsPage(problem.Id, problem.Title, problem.ContestId, problem.Contest.Title, tests));
    }

    public async Task<ServiceResult> AddTestAsync(int problemId, TestCaseInput input, string userId, bool isAdmin)
    {
        var problem = await this.dbContext.Problems.Include(p => p.Contest).FirstOrDefaultAsync(p => p.Id == problemId);
        if (problem == null)
        {
            return ServiceResult.NotFound("Задачата не е намерена.");
        }

        if (!ContestsService.CanManage(problem.Contest, userId, isAdmin))
        {
            return ServiceResult.Forbidden();
        }

        if (string.IsNullOrEmpty(input.ExpectedOutput))
        {
            return ServiceResult.Invalid("Въведете очаквания изход.");
        }

        if (input.Points < 0)
        {
            return ServiceResult.Invalid("Точките не може да са отрицателни.");
        }

        var nextIndex = (await this.dbContext.TestCases.Where(t => t.ProblemId == problemId).MaxAsync(t => (int?)t.OrderIndex) ?? 0) + 1;
        this.dbContext.TestCases.Add(new TestCase
        {
            ProblemId = problemId,
            OrderIndex = nextIndex,
            Input = NormalizeNewLines(input.Input),
            ExpectedOutput = NormalizeNewLines(input.ExpectedOutput),
            Points = input.Points,
            IsSample = input.IsSample,
        });

        await this.dbContext.SaveChangesAsync();
        return ServiceResult.Success();
    }

    public async Task<ServiceResult<int>> DeleteTestAsync(int testId, string userId, bool isAdmin)
    {
        var test = await this.dbContext.TestCases
            .Include(t => t.Problem).ThenInclude(p => p.Contest)
            .FirstOrDefaultAsync(t => t.Id == testId);

        if (test == null)
        {
            return ServiceResult<int>.NotFound("Тестът не е намерен.");
        }

        if (!ContestsService.CanManage(test.Problem.Contest, userId, isAdmin))
        {
            return ServiceResult<int>.Forbidden();
        }

        this.dbContext.TestCases.Remove(test);
        await this.dbContext.SaveChangesAsync();
        return ServiceResult<int>.Success(test.ProblemId);
    }

    internal static string? Validate(ProblemInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Title))
        {
            return "Въведете име на задачата.";
        }

        if (string.IsNullOrWhiteSpace(input.Statement))
        {
            return "Въведете условие на задачата.";
        }

        if (input.TimeLimitMs is < 100 or > 20_000)
        {
            return "Лимитът за време трябва да е от 100 до 20 000 ms.";
        }

        if (input.MemoryLimitMb is < 16 or > 1024)
        {
            return "Лимитът за памет трябва да е от 16 до 1024 MB.";
        }

        return null;
    }

    private static void Map(ProblemInput input, Problem problem)
    {
        problem.Title = input.Title.Trim();
        problem.Statement = input.Statement.Trim();
        problem.TimeLimitMs = input.TimeLimitMs;
        problem.MemoryLimitMb = input.MemoryLimitMb;
        problem.CheckerType = input.CheckerType;
    }

    private static string NormalizeNewLines(string text) => text.Replace("\r\n", "\n");
}
