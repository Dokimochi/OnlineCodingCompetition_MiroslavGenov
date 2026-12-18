namespace OnlineCodingCompetition.Judge.Execution;

/// <summary>Резултат от едно пускане на външна програма.</summary>
public record ProcessRunResult
{
    public int ExitCode { get; init; }

    public string Output { get; init; } = string.Empty;

    public string Error { get; init; } = string.Empty;

    public int TimeMs { get; init; }

    public int PeakMemoryKb { get; init; }

    public bool TimedOut { get; init; }

    public bool MemoryExceeded { get; init; }

    public bool OutputExceeded { get; init; }

    /// <summary>Програмата не можа да се стартира (например липсва компилатор на сървъра).</summary>
    public bool FailedToStart { get; init; }
}
