namespace OnlineCodingCompetition.Services.Contests;

using OnlineCodingCompetition.Data.Entities;

/// <summary>Състояние на състезанието спрямо текущото време.</summary>
public enum ContestStatus
{
    /// <summary>Не е публикувано; вижда се само от организатора.</summary>
    Draft,

    /// <summary>Записването още не е започнало.</summary>
    Upcoming,

    RegistrationOpen,

    /// <summary>Записването е приключило, но състезанието още не е започнало.</summary>
    RegistrationClosed,

    Running,

    Finished,
}

public static class ContestStatusCalculator
{
    public static ContestStatus Calculate(Contest contest, DateTime utcNow) =>
        Calculate(contest.IsPublished, contest.RegistrationStart, contest.RegistrationEnd, contest.StartTime, contest.EndTime, utcNow);

    public static ContestStatus Calculate(
        bool isPublished, DateTime registrationStart, DateTime registrationEnd, DateTime startTime, DateTime endTime, DateTime utcNow)
    {
        if (!isPublished)
        {
            return ContestStatus.Draft;
        }

        if (utcNow >= endTime)
        {
            return ContestStatus.Finished;
        }

        if (utcNow >= startTime)
        {
            return ContestStatus.Running;
        }

        if (utcNow < registrationStart)
        {
            return ContestStatus.Upcoming;
        }

        return utcNow <= registrationEnd ? ContestStatus.RegistrationOpen : ContestStatus.RegistrationClosed;
    }

    public static string ToText(this ContestStatus status) => status switch
    {
        ContestStatus.Draft => "Чернова",
        ContestStatus.Upcoming => "Предстои",
        ContestStatus.RegistrationOpen => "Записване",
        ContestStatus.RegistrationClosed => "Предстои старт",
        ContestStatus.Running => "Тече",
        ContestStatus.Finished => "Приключило",
        _ => status.ToString(),
    };
}
