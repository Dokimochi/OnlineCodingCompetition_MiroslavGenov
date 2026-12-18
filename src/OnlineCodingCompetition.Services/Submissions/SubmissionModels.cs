namespace OnlineCodingCompetition.Services.Submissions;

using OnlineCodingCompetition.Data.Enums;

public record SubmissionSummary(
    int Id,
    int ProblemId,
    string ProblemTitle,
    int ContestId,
    string ContestTitle,
    string UserName,
    string LanguageName,
    SubmissionStatus Status,
    int? Points,
    int MaxPoints,
    DateTime SubmittedOn,
    int? ExecutionTimeMs,
    int? MemoryUsedKb);

/// <summary>Резултат по един тест. Входът и очакваният изход се показват само за примерните тестове и на организатора.</summary>
public record TestResultItem(
    int Number,
    bool IsSample,
    TestVerdict Verdict,
    int TimeMs,
    int MemoryKb,
    int Points,
    int MaxPoints,
    string? Message,
    string? Input,
    string? ExpectedOutput);

public record SubmissionDetails
{
    public int Id { get; init; }

    public int ProblemId { get; init; }

    public string ProblemTitle { get; init; } = null!;

    public int ContestId { get; init; }

    public string ContestTitle { get; init; } = null!;

    public string UserName { get; init; } = null!;

    public string LanguageName { get; init; } = null!;

    public string SourceCode { get; init; } = null!;

    public SubmissionStatus Status { get; init; }

    public int? Points { get; init; }

    public int MaxPoints { get; init; }

    public string? CompilerOutput { get; init; }

    public int? ExecutionTimeMs { get; init; }

    public int? MemoryUsedKb { get; init; }

    public int TimeLimitMs { get; init; }

    public int MemoryLimitMb { get; init; }

    public DateTime SubmittedOn { get; init; }

    public DateTime? JudgedOn { get; init; }

    public bool IsPractice { get; init; }

    public bool CanRejudge { get; init; }

    public IReadOnlyList<TestResultItem> Tests { get; init; } = Array.Empty<TestResultItem>();
}

public record SubmissionStatusInfo(SubmissionStatus Status, int? Points, bool IsFinal);

/// <summary>Страницата за наблюдение на проверките.</summary>
public record MonitoringPage(int QueuedCount, int RunningCount, int SystemErrorCount, IReadOnlyList<SubmissionSummary> Submissions);
