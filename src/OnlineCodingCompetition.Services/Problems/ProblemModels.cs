namespace OnlineCodingCompetition.Services.Problems;

using OnlineCodingCompetition.Data.Enums;
using OnlineCodingCompetition.Services.Contests;
using OnlineCodingCompetition.Services.Submissions;

public record SampleTest(string Input, string Output);

public record LanguageOption(int Id, string Name);

/// <summary>Страницата на задачата за участника.</summary>
public record ProblemPage
{
    public int Id { get; init; }

    public int ContestId { get; init; }

    public string ContestTitle { get; init; } = null!;

    public ContestStatus ContestStatus { get; init; }

    public string Label { get; init; } = null!;

    public string Title { get; init; } = null!;

    public string Statement { get; init; } = null!;

    public int TimeLimitMs { get; init; }

    public int MemoryLimitMb { get; init; }

    public CheckerType CheckerType { get; init; }

    public int MaxPoints { get; init; }

    public IReadOnlyList<SampleTest> Samples { get; init; } = Array.Empty<SampleTest>();

    public bool CanSubmit { get; init; }

    /// <summary>Защо не може да се изпрати решение.</summary>
    public string? SubmitBlockedReason { get; init; }

    /// <summary>Състезанието е приключило; решенията са за тренировка и не влизат в класирането.</summary>
    public bool IsPractice { get; init; }

    public bool CanManage { get; init; }

    public IReadOnlyList<LanguageOption> Languages { get; init; } = Array.Empty<LanguageOption>();

    public IReadOnlyList<SubmissionSummary> MySubmissions { get; init; } = Array.Empty<SubmissionSummary>();
}

/// <summary>Данните от формата за задача.</summary>
public class ProblemInput
{
    public string Title { get; set; } = string.Empty;

    public string Statement { get; set; } = string.Empty;

    public int TimeLimitMs { get; set; } = 1000;

    public int MemoryLimitMb { get; set; } = 256;

    public CheckerType CheckerType { get; set; } = CheckerType.Tokens;
}

public record ProblemEditData(int ContestId, string ContestTitle, ProblemInput Input);

/// <summary>Данните от формата за тест.</summary>
public class TestCaseInput
{
    public string Input { get; set; } = string.Empty;

    public string ExpectedOutput { get; set; } = string.Empty;

    public int Points { get; set; }

    public bool IsSample { get; set; }
}

public record TestCaseItem(int Id, int OrderIndex, string Input, string ExpectedOutput, int Points, bool IsSample);

/// <summary>Страницата с тестовете на задача (за организатора).</summary>
public record ProblemTestsPage(
    int ProblemId,
    string ProblemTitle,
    int ContestId,
    string ContestTitle,
    IReadOnlyList<TestCaseItem> Tests)
{
    public int TotalPoints => this.Tests.Sum(t => t.Points);
}
