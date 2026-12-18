namespace OnlineCodingCompetition.Services.Submissions;

using Microsoft.EntityFrameworkCore;
using OnlineCodingCompetition.Data;
using OnlineCodingCompetition.Data.Common;
using OnlineCodingCompetition.Data.Entities;
using OnlineCodingCompetition.Data.Enums;
using OnlineCodingCompetition.Services.Common;
using OnlineCodingCompetition.Services.Contests;

public class SubmissionsService : ISubmissionsService
{
    /// <summary>Минимално време между две решения на един потребител.</summary>
    public static readonly TimeSpan MinInterval = TimeSpan.FromSeconds(5);

    private readonly ApplicationDbContext dbContext;
    private readonly IDateTimeProvider clock;

    public SubmissionsService(ApplicationDbContext dbContext, IDateTimeProvider clock)
    {
        this.dbContext = dbContext;
        this.clock = clock;
    }

    public async Task<ServiceResult<int>> SubmitAsync(int problemId, int languageId, string sourceCode, string userId, bool isAdmin)
    {
        var problem = await this.dbContext.Problems.Include(p => p.Contest).FirstOrDefaultAsync(p => p.Id == problemId);
        if (problem == null)
        {
            return ServiceResult<int>.NotFound("Задачата не е намерена.");
        }

        var canManage = ContestsService.CanManage(problem.Contest, userId, isAdmin);
        if (!problem.Contest.IsPublished && !canManage)
        {
            return ServiceResult<int>.NotFound("Задачата не е намерена.");
        }

        var now = this.clock.UtcNow;
        var access = await SubmissionRules.CheckAsync(this.dbContext, problem.Contest, userId, canManage, now);
        if (!access.CanSubmit)
        {
            return ServiceResult<int>.Forbidden(access.Reason ?? "Не може да изпратите решение.");
        }

        if (!await this.dbContext.ProgrammingLanguages.AnyAsync(l => l.Id == languageId && l.IsEnabled))
        {
            return ServiceResult<int>.Invalid("Изберете език за програмиране.");
        }

        if (string.IsNullOrWhiteSpace(sourceCode))
        {
            return ServiceResult<int>.Invalid("Въведете кода на решението.");
        }

        if (sourceCode.Length > DataConstants.SourceCodeMaxLength)
        {
            return ServiceResult<int>.Invalid($"Кодът е твърде дълъг (най-много {DataConstants.SourceCodeMaxLength} символа).");
        }

        var lastSubmission = await this.dbContext.Submissions
            .Where(s => s.UserId == userId)
            .OrderByDescending(s => s.SubmittedOn)
            .Select(s => (DateTime?)s.SubmittedOn)
            .FirstOrDefaultAsync();

        if (lastSubmission.HasValue && now - lastSubmission.Value < MinInterval)
        {
            return ServiceResult<int>.Invalid("Изчакайте няколко секунди преди следващото решение.");
        }

        var submission = new Submission
        {
            ProblemId = problemId,
            UserId = userId,
            ProgrammingLanguageId = languageId,
            SourceCode = sourceCode,
            Status = SubmissionStatus.Queued,
            SubmittedOn = now,
        };

        this.dbContext.Submissions.Add(submission);
        await this.dbContext.SaveChangesAsync();
        return ServiceResult<int>.Success(submission.Id);
    }

    public async Task<IReadOnlyList<SubmissionSummary>> GetForUserAsync(string userId, int? problemId = null, int take = 100) =>
        await this.Summaries(this.dbContext.Submissions.Where(s => s.UserId == userId && (problemId == null || s.ProblemId == problemId)))
            .Take(take)
            .ToListAsync();

    public async Task<ServiceResult<SubmissionDetails>> GetDetailsAsync(int id, string userId, bool isAdmin)
    {
        var submission = await this.dbContext.Submissions
            .AsNoTracking()
            .Include(s => s.User)
            .Include(s => s.ProgrammingLanguage)
            .Include(s => s.Problem).ThenInclude(p => p.Contest)
            .Include(s => s.Problem).ThenInclude(p => p.TestCases)
            .Include(s => s.TestResults)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (submission == null)
        {
            return ServiceResult<SubmissionDetails>.NotFound("Решението не е намерено.");
        }

        var canManage = ContestsService.CanManage(submission.Problem.Contest, userId, isAdmin);
        if (submission.UserId != userId && !canManage)
        {
            return ServiceResult<SubmissionDetails>.NotFound("Решението не е намерено.");
        }

        var tests = submission.Problem.TestCases.OrderBy(t => t.OrderIndex).ToList();
        var results = submission.TestResults.ToDictionary(r => r.TestCaseId);
        var testItems = new List<TestResultItem>();
        for (var i = 0; i < tests.Count; i++)
        {
            if (!results.TryGetValue(tests[i].Id, out var result))
            {
                continue;
            }

            var showData = tests[i].IsSample || canManage;
            testItems.Add(new TestResultItem(
                i + 1,
                tests[i].IsSample,
                result.Verdict,
                result.ExecutionTimeMs,
                result.MemoryUsedKb,
                result.PointsAwarded,
                tests[i].Points,
                result.CheckerMessage,
                showData ? tests[i].Input : null,
                showData ? tests[i].ExpectedOutput : null));
        }

        return ServiceResult<SubmissionDetails>.Success(new SubmissionDetails
        {
            Id = submission.Id,
            ProblemId = submission.ProblemId,
            ProblemTitle = submission.Problem.Title,
            ContestId = submission.Problem.ContestId,
            ContestTitle = submission.Problem.Contest.Title,
            UserName = $"{submission.User.FirstName} {submission.User.LastName}",
            LanguageName = submission.ProgrammingLanguage.Name,
            SourceCode = submission.SourceCode,
            Status = submission.Status,
            Points = submission.Points,
            MaxPoints = tests.Sum(t => t.Points),
            CompilerOutput = submission.CompilerOutput,
            ExecutionTimeMs = submission.ExecutionTimeMs,
            MemoryUsedKb = submission.MemoryUsedKb,
            TimeLimitMs = submission.Problem.TimeLimitMs,
            MemoryLimitMb = submission.Problem.MemoryLimitMb,
            SubmittedOn = submission.SubmittedOn,
            JudgedOn = submission.JudgedOn,
            IsPractice = submission.SubmittedOn > submission.Problem.Contest.EndTime,
            CanRejudge = canManage && submission.Status.IsFinal(),
            Tests = testItems,
        });
    }

    public async Task<ServiceResult<SubmissionStatusInfo>> GetStatusAsync(int id, string userId, bool isAdmin)
    {
        var data = await this.dbContext.Submissions
            .AsNoTracking()
            .Where(s => s.Id == id)
            .Select(s => new { s.UserId, s.Status, s.Points, s.Problem.Contest })
            .FirstOrDefaultAsync();

        if (data == null || (data.UserId != userId && !ContestsService.CanManage(data.Contest, userId, isAdmin)))
        {
            return ServiceResult<SubmissionStatusInfo>.NotFound("Решението не е намерено.");
        }

        return ServiceResult<SubmissionStatusInfo>.Success(new SubmissionStatusInfo(data.Status, data.Points, data.Status.IsFinal()));
    }

    public async Task<MonitoringPage> GetMonitoringAsync(string userId, bool isAdmin, int take = 100)
    {
        var managed = this.dbContext.Submissions.Where(s => isAdmin || s.Problem.Contest.CreatorId == userId);

        var counts = await managed
            .GroupBy(s => s.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Status, x => x.Count);

        return new MonitoringPage(
            counts.GetValueOrDefault(SubmissionStatus.Queued),
            counts.GetValueOrDefault(SubmissionStatus.Running),
            counts.GetValueOrDefault(SubmissionStatus.SystemError),
            await this.Summaries(managed).Take(take).ToListAsync());
    }

    public async Task<ServiceResult> RejudgeAsync(int id, string userId, bool isAdmin)
    {
        var submission = await this.dbContext.Submissions
            .Include(s => s.Problem).ThenInclude(p => p.Contest)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (submission == null)
        {
            return ServiceResult.NotFound("Решението не е намерено.");
        }

        if (!ContestsService.CanManage(submission.Problem.Contest, userId, isAdmin))
        {
            return ServiceResult.Forbidden();
        }

        if (!submission.Status.IsFinal())
        {
            return ServiceResult.Invalid("Решението още се проверява.");
        }

        submission.Status = SubmissionStatus.Queued;
        submission.Points = null;
        submission.CompilerOutput = null;
        submission.ExecutionTimeMs = null;
        submission.MemoryUsedKb = null;
        submission.JudgedOn = null;
        await this.dbContext.SaveChangesAsync();
        return ServiceResult.Success();
    }

    private IQueryable<SubmissionSummary> Summaries(IQueryable<Submission> query) =>
        query
            .AsNoTracking()
            .OrderByDescending(s => s.SubmittedOn).ThenByDescending(s => s.Id)
            .Select(s => new SubmissionSummary(
                s.Id,
                s.ProblemId,
                s.Problem.Title,
                s.Problem.ContestId,
                s.Problem.Contest.Title,
                s.User.FirstName + " " + s.User.LastName,
                s.ProgrammingLanguage.Name,
                s.Status,
                s.Points,
                s.Problem.TestCases.Sum(t => t.Points),
                s.SubmittedOn,
                s.ExecutionTimeMs,
                s.MemoryUsedKb));
}
