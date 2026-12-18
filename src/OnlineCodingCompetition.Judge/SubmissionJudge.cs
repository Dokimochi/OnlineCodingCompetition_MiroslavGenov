namespace OnlineCodingCompetition.Judge;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OnlineCodingCompetition.Data;
using OnlineCodingCompetition.Data.Common;
using OnlineCodingCompetition.Data.Entities;
using OnlineCodingCompetition.Data.Enums;
using OnlineCodingCompetition.Judge.Checkers;
using OnlineCodingCompetition.Judge.Compilation;
using OnlineCodingCompetition.Judge.Execution;

/// <summary>
/// Проверява едно решение: компилира го, пуска го на всеки тест в отделен процес
/// с лимит за време и памет, сравнява изхода и записва точките.
/// </summary>
public class SubmissionJudge
{
    private const int MessageMaxLength = DataConstants.CheckerMessageMaxLength;

    private readonly ApplicationDbContext dbContext;
    private readonly CompilerFactory compilers;
    private readonly CheckerFactory checkers;
    private readonly ProcessRunner runner;
    private readonly JudgeOptions options;
    private readonly ILogger<SubmissionJudge> logger;

    public SubmissionJudge(
        ApplicationDbContext dbContext,
        CompilerFactory compilers,
        CheckerFactory checkers,
        ProcessRunner runner,
        IOptions<JudgeOptions> options,
        ILogger<SubmissionJudge> logger)
    {
        this.dbContext = dbContext;
        this.compilers = compilers;
        this.checkers = checkers;
        this.runner = runner;
        this.options = options.Value;
        this.logger = logger;
    }

    public async Task JudgeAsync(int submissionId, CancellationToken cancellationToken = default)
    {
        var submission = await this.dbContext.Submissions
            .Include(s => s.ProgrammingLanguage)
            .Include(s => s.TestResults)
            .Include(s => s.Problem).ThenInclude(p => p.TestCases)
            .FirstOrDefaultAsync(s => s.Id == submissionId, cancellationToken);

        if (submission == null)
        {
            return;
        }

        submission.Status = SubmissionStatus.Running;
        this.dbContext.SubmissionTestResults.RemoveRange(submission.TestResults);
        await this.dbContext.SaveChangesAsync(cancellationToken);
        submission.TestResults.Clear();

        var workingDirectory = Path.Combine(
            this.options.WorkDirectory ?? Path.GetTempPath(), "occ-judge", $"{submission.Id}-{Guid.NewGuid():N}");
        Directory.CreateDirectory(workingDirectory);

        try
        {
            await this.RunAsync(submission, workingDirectory, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            this.logger.LogError(ex, "Решение {SubmissionId} не можа да се провери.", submission.Id);
            submission.TestResults.Clear();
            submission.Status = SubmissionStatus.SystemError;
            submission.Points = null;
            submission.CompilerOutput = "Възникна грешка при проверката. Организаторът може да провери решението отново.";
        }
        finally
        {
            TryDelete(workingDirectory);
        }

        submission.JudgedOn = DateTime.UtcNow;
        this.dbContext.Notifications.Add(new Notification
        {
            UserId = submission.UserId,
            Title = "Решението е проверено",
            Message = $"„{submission.Problem.Title}“: {submission.Status.ToText()}, {submission.Points ?? 0} т.",
            Link = $"/Submissions/Details/{submission.Id}",
            CreatedOn = DateTime.UtcNow,
        });

        await this.dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task RunAsync(Submission submission, string workingDirectory, CancellationToken cancellationToken)
    {
        var language = submission.ProgrammingLanguage;
        var problem = submission.Problem;

        await File.WriteAllTextAsync(Path.Combine(workingDirectory, language.SourceFileName), submission.SourceCode, cancellationToken);

        var compile = await this.compilers.Get(language).CompileAsync(workingDirectory, language, cancellationToken);
        if (!compile.Succeeded)
        {
            submission.Status = compile.SystemFailure ? SubmissionStatus.SystemError : SubmissionStatus.CompilationError;
            submission.Points = compile.SystemFailure ? null : 0;
            submission.CompilerOutput = compile.Output;
            return;
        }

        submission.CompilerOutput = string.IsNullOrWhiteSpace(compile.Output) ? null : compile.Output;
        var checker = this.checkers.Get(problem.CheckerType);
        var outputLimitChars = this.options.OutputLimitKb * 1024;

        foreach (var test in problem.TestCases.OrderBy(t => t.OrderIndex))
        {
            var run = await this.runner.RunAsync(
                language.RunCommand, workingDirectory, test.Input, problem.TimeLimitMs,
                problem.MemoryLimitMb * 1024, outputLimitChars, cancellationToken);

            if (run.FailedToStart)
            {
                submission.TestResults.Clear();
                submission.Status = SubmissionStatus.SystemError;
                submission.Points = null;
                submission.CompilerOutput = run.Error;
                return;
            }

            var (verdict, message) = Evaluate(run, test, checker, problem);
            submission.TestResults.Add(new SubmissionTestResult
            {
                TestCaseId = test.Id,
                Verdict = verdict,
                ExecutionTimeMs = run.TimeMs,
                MemoryUsedKb = run.PeakMemoryKb,
                PointsAwarded = verdict == TestVerdict.Accepted ? test.Points : 0,
                CheckerMessage = message,
            });
        }

        var results = submission.TestResults.ToList();
        var firstFailed = results.Select(r => r.Verdict).FirstOrDefault(v => v != TestVerdict.Accepted);
        submission.Status = firstFailed switch
        {
            TestVerdict.WrongAnswer => SubmissionStatus.WrongAnswer,
            TestVerdict.TimeLimitExceeded => SubmissionStatus.TimeLimitExceeded,
            TestVerdict.MemoryLimitExceeded => SubmissionStatus.MemoryLimitExceeded,
            TestVerdict.RuntimeError => SubmissionStatus.RuntimeError,
            _ => SubmissionStatus.Accepted,
        };
        submission.Points = results.Sum(r => r.PointsAwarded);
        submission.ExecutionTimeMs = results.Count == 0 ? 0 : results.Max(r => r.ExecutionTimeMs);
        submission.MemoryUsedKb = results.Count == 0 ? 0 : results.Max(r => r.MemoryUsedKb);
    }

    private static (TestVerdict Verdict, string? Message) Evaluate(
        ProcessRunResult run, TestCase test, IOutputChecker checker, Problem problem)
    {
        if (run.TimedOut)
        {
            return (TestVerdict.TimeLimitExceeded, $"Програмата работи повече от {problem.TimeLimitMs} ms.");
        }

        if (run.MemoryExceeded)
        {
            return (TestVerdict.MemoryLimitExceeded, $"Програмата използва повече от {problem.MemoryLimitMb} MB.");
        }

        if (run.OutputExceeded)
        {
            return (TestVerdict.RuntimeError, "Изходът е твърде голям.");
        }

        if (run.ExitCode != 0)
        {
            var error = run.Error.Trim();
            var message = $"Програмата завърши с код {run.ExitCode}." + (error.Length > 0 ? " " + error : string.Empty);
            return (TestVerdict.RuntimeError, Shorten(message));
        }

        return checker.IsCorrect(test.ExpectedOutput, run.Output)
            ? (TestVerdict.Accepted, null)
            : (TestVerdict.WrongAnswer, "Изходът не съвпада с очаквания.");
    }

    private static string Shorten(string text) =>
        text.Length <= MessageMaxLength ? text : text[..(MessageMaxLength - 1)] + "…";

    private static void TryDelete(string directory)
    {
        try
        {
            Directory.Delete(directory, recursive: true);
        }
        catch (IOException)
        {
            // Файлът може да е още зает. Временната папка се чисти от системата.
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}
