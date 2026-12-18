namespace OnlineCodingCompetition.Services.Submissions;

using Microsoft.EntityFrameworkCore;
using OnlineCodingCompetition.Data;
using OnlineCodingCompetition.Data.Entities;
using OnlineCodingCompetition.Services.Contests;

/// <summary>Кой може да вижда задачите на състезанието и да изпраща решения.</summary>
public record ProblemAccess(bool CanView, bool CanSubmit, bool IsPractice, string? Reason);

public static class SubmissionRules
{
    public static async Task<ProblemAccess> CheckAsync(
        ApplicationDbContext dbContext, Contest contest, string? userId, bool canManage, DateTime utcNow)
    {
        var status = ContestStatusCalculator.Calculate(contest, utcNow);

        // Организаторът вижда задачите и може да ги пробва по всяко време; решенията му не влизат в класирането.
        if (canManage)
        {
            return new ProblemAccess(true, true, status == ContestStatus.Finished, null);
        }

        if (status == ContestStatus.Finished)
        {
            return userId == null
                ? new ProblemAccess(true, false, true, "Влезте в профила си, за да изпратите решение.")
                : new ProblemAccess(true, true, true, null);
        }

        if (status != ContestStatus.Running)
        {
            return new ProblemAccess(false, false, false, "Задачите ще се видят при старта на състезанието.");
        }

        if (userId == null)
        {
            return new ProblemAccess(false, false, false, "Влезте в профила си. Задачите се виждат само от записаните участници.");
        }

        var participant = await dbContext.ContestParticipants
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.ContestId == contest.Id && p.UserId == userId);

        if (participant == null)
        {
            return new ProblemAccess(false, false, false, "Задачите се виждат само от записаните участници.");
        }

        return participant.IsDisqualified
            ? new ProblemAccess(true, false, false, "Дисквалифицирани сте от това състезание.")
            : new ProblemAccess(true, true, false, null);
    }
}
