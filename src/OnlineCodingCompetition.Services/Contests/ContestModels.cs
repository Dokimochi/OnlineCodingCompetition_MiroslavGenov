namespace OnlineCodingCompetition.Services.Contests;

using OnlineCodingCompetition.Data.Enums;

/// <summary>Състезание в списъка.</summary>
public record ContestSummary(
    int Id,
    string Title,
    DateTime RegistrationStart,
    DateTime RegistrationEnd,
    DateTime StartTime,
    DateTime EndTime,
    ContestStatus Status,
    ScoringType ScoringType,
    int ParticipantsCount,
    int ProblemsCount);

/// <summary>Задача в страницата на състезанието.</summary>
/// <param name="MyBestPoints">Най-добрият резултат на текущия потребител; празно, ако не е изпращал.</param>
public record ProblemSummary(int Id, string Label, string Title, int MaxPoints, int? MyBestPoints);

public record ContestDetails
{
    public int Id { get; init; }

    public string Title { get; init; } = null!;

    public string Description { get; init; } = null!;

    public DateTime RegistrationStart { get; init; }

    public DateTime RegistrationEnd { get; init; }

    public DateTime StartTime { get; init; }

    public DateTime EndTime { get; init; }

    public ScoringType ScoringType { get; init; }

    public byte? MinGrade { get; init; }

    public byte? MaxGrade { get; init; }

    public int? MaxParticipants { get; init; }

    public int ParticipantsCount { get; init; }

    public string CreatorName { get; init; } = null!;

    public ContestStatus Status { get; init; }

    public bool IsRegistered { get; init; }

    public bool CanRegister { get; init; }

    /// <summary>Защо потребителят не може да се запише (празно, ако може или вече е записан).</summary>
    public string? RegistrationBlockedReason { get; init; }

    public bool ProblemsVisible { get; init; }

    /// <summary>Защо задачите не се виждат.</summary>
    public string? ProblemsHiddenReason { get; init; }

    public IReadOnlyList<ProblemSummary> Problems { get; init; } = Array.Empty<ProblemSummary>();

    public bool CanManage { get; init; }
}

/// <summary>Данните от формата за създаване и редакция. Датите са в UTC.</summary>
public class ContestInput
{
    public string Title { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public DateTime RegistrationStart { get; set; }

    public DateTime RegistrationEnd { get; set; }

    public DateTime StartTime { get; set; }

    public DateTime EndTime { get; set; }

    public ScoringType ScoringType { get; set; } = ScoringType.Ioi;

    public byte? MinGrade { get; set; }

    public byte? MaxGrade { get; set; }

    public int? MaxParticipants { get; set; }

    public bool IsPublished { get; set; }
}

/// <summary>Състезание в списъка на организатора.</summary>
public record ManagedContest(
    int Id,
    string Title,
    ContestStatus Status,
    DateTime StartTime,
    DateTime EndTime,
    int ProblemsCount,
    int ParticipantsCount,
    int SubmissionsCount,
    string CreatorName);

/// <summary>Задача в страницата за управление, със статистика.</summary>
public record ManagedProblem(
    int Id,
    string Label,
    string Title,
    int TestsCount,
    int MaxPoints,
    int SubmissionsCount,
    int AcceptedCount,
    int SolvedByCount);

public record ManagedParticipant(string UserId, string Name, string Email, string? School, byte? Grade, DateTime RegisteredOn);

/// <summary>Страницата за управление на едно състезание.</summary>
public record ContestManagePage(
    int Id,
    string Title,
    ContestStatus Status,
    DateTime StartTime,
    DateTime EndTime,
    IReadOnlyList<ManagedProblem> Problems,
    IReadOnlyList<ManagedParticipant> Participants,
    int SubmissionsCount);
