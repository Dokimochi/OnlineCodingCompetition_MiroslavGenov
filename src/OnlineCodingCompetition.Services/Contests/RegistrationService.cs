namespace OnlineCodingCompetition.Services.Contests;

using Microsoft.EntityFrameworkCore;
using OnlineCodingCompetition.Data;
using OnlineCodingCompetition.Data.Entities;
using OnlineCodingCompetition.Services.Common;

public class RegistrationService : IRegistrationService
{
    private readonly ApplicationDbContext dbContext;
    private readonly IDateTimeProvider clock;

    public RegistrationService(ApplicationDbContext dbContext, IDateTimeProvider clock)
    {
        this.dbContext = dbContext;
        this.clock = clock;
    }

    public async Task<ServiceResult> RegisterAsync(int contestId, string userId)
    {
        var contest = await this.dbContext.Contests.FirstOrDefaultAsync(c => c.Id == contestId);
        var user = await this.dbContext.Users.FirstOrDefaultAsync(u => u.Id == userId);
        if (contest == null || user == null)
        {
            return ServiceResult.NotFound("Състезанието не е намерено.");
        }

        var now = this.clock.UtcNow;
        var alreadyRegistered = await this.dbContext.ContestParticipants.AnyAsync(p => p.ContestId == contestId && p.UserId == userId);
        var participantsCount = await this.dbContext.ContestParticipants.CountAsync(p => p.ContestId == contestId);

        var error = RegistrationRules.Check(contest, user.Grade, alreadyRegistered, participantsCount, now);
        if (error != null)
        {
            return ServiceResult.Invalid(error);
        }

        this.dbContext.ContestParticipants.Add(new ContestParticipant
        {
            ContestId = contestId,
            UserId = userId,
            Grade = user.Grade,
            RegisteredOn = now,
        });

        this.dbContext.Notifications.Add(new Notification
        {
            UserId = userId,
            Title = "Записахте се за състезание",
            Message = $"Записахте се за „{contest.Title}“.",
            Link = $"/Contests/Details/{contestId}",
            CreatedOn = now,
        });

        await this.dbContext.SaveChangesAsync();
        return ServiceResult.Success();
    }
}
