namespace OnlineCodingCompetition.Tests.Judge;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using OnlineCodingCompetition.Data.Common;
using OnlineCodingCompetition.Data.Entities;
using OnlineCodingCompetition.Data.Enums;
using OnlineCodingCompetition.Judge;
using OnlineCodingCompetition.Judge.Checkers;
using OnlineCodingCompetition.Judge.Compilation;
using OnlineCodingCompetition.Judge.Execution;
using OnlineCodingCompetition.Tests.Infrastructure;

/// <summary>Проверка на истински решения на всички езици. Тестовете за липсващ компилатор се пропускат.</summary>
public class SubmissionJudgeTests : IDisposable
{
    private const string PythonSum = "a, b = map(int, input().split())\nprint(a + b)\n";

    private readonly TestDatabase db = new();
    private readonly Problem problem;
    private readonly ApplicationUser student;

    public SubmissionJudgeTests()
    {
        var organizer = this.db.AddUser(null);
        this.student = this.db.AddUser();
        var contest = this.db.AddContest(organizer);
        this.db.Register(contest, this.student);
        this.problem = this.db.AddProblem(contest, 40, 60);
    }

    public void Dispose() => this.db.Dispose();

    [SkippableFact]
    public async Task Python_CorrectSolution_IsAccepted()
    {
        Skip.IfNot(Tools.Exists("python3"), "Няма python3.");

        var submission = await this.JudgeAsync(LanguageCodes.Python, PythonSum);

        Assert.Equal(SubmissionStatus.Accepted, submission.Status);
        Assert.Equal(100, submission.Points);
        Assert.Equal(3, submission.TestResults.Count);
        Assert.All(submission.TestResults, r => Assert.Equal(TestVerdict.Accepted, r.Verdict));
        Assert.NotNull(submission.JudgedOn);
    }

    [SkippableFact]
    public async Task Python_WrongOnOneTest_GetsPartialPoints()
    {
        Skip.IfNot(Tools.Exists("python3"), "Няма python3.");

        // Грешно за отрицателни числа: тестът "-5 5" (60 т.) не минава, тестът "10 20" (40 т.) минава.
        var submission = await this.JudgeAsync(LanguageCodes.Python, "a, b = map(int, input().split())\nprint(abs(a) + abs(b))\n");

        Assert.Equal(SubmissionStatus.WrongAnswer, submission.Status);
        Assert.Equal(40, submission.Points);
    }

    [SkippableFact]
    public async Task Python_Exception_IsRuntimeError()
    {
        Skip.IfNot(Tools.Exists("python3"), "Няма python3.");

        var submission = await this.JudgeAsync(LanguageCodes.Python, "raise ValueError('boom')\n");

        Assert.Equal(SubmissionStatus.RuntimeError, submission.Status);
        Assert.Equal(0, submission.Points);
        Assert.Contains("ValueError", submission.TestResults.First().CheckerMessage);
    }

    [SkippableFact]
    public async Task Python_InfiniteLoop_IsTimeLimitExceeded()
    {
        Skip.IfNot(Tools.Exists("python3"), "Няма python3.");
        this.problem.TimeLimitMs = 300;
        await this.db.Context.SaveChangesAsync();

        var submission = await this.JudgeAsync(LanguageCodes.Python, "while True:\n    pass\n");

        Assert.Equal(SubmissionStatus.TimeLimitExceeded, submission.Status);
    }

    [SkippableFact]
    public async Task Cpp_CorrectSolution_IsAccepted()
    {
        Skip.IfNot(Tools.Exists("g++"), "Няма g++.");

        var submission = await this.JudgeAsync(
            LanguageCodes.Cpp,
            "#include <iostream>\nint main() { long long a, b; std::cin >> a >> b; std::cout << a + b << std::endl; }\n");

        Assert.Equal(SubmissionStatus.Accepted, submission.Status);
    }

    [SkippableFact]
    public async Task Cpp_SyntaxError_IsCompilationErrorWithCompilerOutput()
    {
        Skip.IfNot(Tools.Exists("g++"), "Няма g++.");

        var submission = await this.JudgeAsync(LanguageCodes.Cpp, "int main() { return 0 }\n");

        Assert.Equal(SubmissionStatus.CompilationError, submission.Status);
        Assert.Equal(0, submission.Points);
        Assert.Contains("error", submission.CompilerOutput);
        Assert.Empty(submission.TestResults);
    }

    [Fact]
    public async Task CSharp_TopLevelStatements_AreCompiledWithRoslynAndAccepted()
    {
        var submission = await this.JudgeAsync(
            LanguageCodes.CSharp,
            "var parts = Console.ReadLine()!.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(long.Parse).ToArray();\nConsole.WriteLine(parts[0] + parts[1]);\n");

        Assert.Equal(SubmissionStatus.Accepted, submission.Status);
        Assert.Equal(100, submission.Points);
    }

    [Fact]
    public async Task CSharp_SyntaxError_IsCompilationError()
    {
        var submission = await this.JudgeAsync(LanguageCodes.CSharp, "Console.WriteLine(\"x\")\n");

        Assert.Equal(SubmissionStatus.CompilationError, submission.Status);
        Assert.Contains("CS1002", submission.CompilerOutput);
    }

    [SkippableFact]
    public async Task Java_CorrectSolution_IsAccepted()
    {
        Skip.IfNot(Tools.Exists("javac") && Tools.Exists("java"), "Няма Java.");

        var submission = await this.JudgeAsync(
            LanguageCodes.Java,
            "import java.util.Scanner;\npublic class Main { public static void main(String[] args) { Scanner s = new Scanner(System.in); long a = s.nextLong(), b = s.nextLong(); System.out.println(a + b); } }\n");

        Assert.Equal(SubmissionStatus.Accepted, submission.Status);
    }

    [SkippableFact]
    public async Task JavaScript_CorrectSolution_IsAccepted()
    {
        Skip.IfNot(Tools.Exists("node"), "Няма node.");

        var submission = await this.JudgeAsync(
            LanguageCodes.JavaScript,
            "const [a, b] = require('fs').readFileSync(0, 'utf8').trim().split(/\\s+/).map(Number);\nconsole.log(a + b);\n");

        Assert.Equal(SubmissionStatus.Accepted, submission.Status);
    }

    [Fact]
    public async Task MissingInterpreter_IsSystemErrorNotStudentsFault()
    {
        var language = await this.db.Context.ProgrammingLanguages.SingleAsync(l => l.Code == LanguageCodes.Python);
        language.RunCommand = "no-such-python-xyz main.py";
        await this.db.Context.SaveChangesAsync();

        var submission = await this.JudgeAsync(LanguageCodes.Python, PythonSum);

        Assert.Equal(SubmissionStatus.SystemError, submission.Status);
        Assert.Null(submission.Points);
    }

    [SkippableFact]
    public async Task Judging_CreatesNotificationForTheStudent()
    {
        Skip.IfNot(Tools.Exists("python3"), "Няма python3.");

        await this.JudgeAsync(LanguageCodes.Python, PythonSum);

        var notification = await this.db.CreateContext().Notifications.SingleAsync(n => n.UserId == this.student.Id);
        Assert.Equal("Решението е проверено", notification.Title);
    }

    private async Task<Submission> JudgeAsync(string languageCode, string code)
    {
        var language = await this.db.Context.ProgrammingLanguages.SingleAsync(l => l.Code == languageCode);
        var submission = new Submission
        {
            ProblemId = this.problem.Id,
            UserId = this.student.Id,
            ProgrammingLanguageId = language.Id,
            SourceCode = code,
            SubmittedOn = TestDatabase.Now,
        };
        this.db.Context.Submissions.Add(submission);
        await this.db.Context.SaveChangesAsync();

        var options = Options.Create(new JudgeOptions());
        var runner = new ProcessRunner();
        var judge = new SubmissionJudge(
            this.db.Context,
            new CompilerFactory(new ICompiler[] { new CSharpRoslynCompiler() }, new CommandCompiler(runner, options)),
            new CheckerFactory(new IOutputChecker[] { new ExactChecker(), new TokensChecker() }),
            runner,
            options,
            NullLogger<SubmissionJudge>.Instance);

        await judge.JudgeAsync(submission.Id);

        return await this.db.CreateContext().Submissions
            .Include(s => s.TestResults)
            .SingleAsync(s => s.Id == submission.Id);
    }
}
