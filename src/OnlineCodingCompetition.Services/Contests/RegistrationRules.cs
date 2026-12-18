namespace OnlineCodingCompetition.Services.Contests;

using OnlineCodingCompetition.Data.Entities;

/// <summary>Правилата за записване за състезание. Връща причината за отказ или null, ако записването е позволено.</summary>
public static class RegistrationRules
{
    public static string? Check(Contest contest, byte? userGrade, bool alreadyRegistered, int participantsCount, DateTime utcNow)
    {
        if (!contest.IsPublished)
        {
            return "Състезанието не е публикувано.";
        }

        if (alreadyRegistered)
        {
            return "Вече сте записани за това състезание.";
        }

        if (utcNow < contest.RegistrationStart)
        {
            return "Записването още не е започнало.";
        }

        if (utcNow > contest.RegistrationEnd)
        {
            return "Записването е приключило.";
        }

        if (contest.MinGrade.HasValue || contest.MaxGrade.HasValue)
        {
            if (!userGrade.HasValue)
            {
                return "Попълнете класа си в профила, за да се запишете.";
            }

            if (userGrade < contest.MinGrade || userGrade > contest.MaxGrade)
            {
                return $"Състезанието е за ученици от {contest.MinGrade ?? 1} до {contest.MaxGrade ?? 12} клас.";
            }
        }

        if (contest.MaxParticipants.HasValue && participantsCount >= contest.MaxParticipants.Value)
        {
            return "Няма свободни места.";
        }

        return null;
    }
}
