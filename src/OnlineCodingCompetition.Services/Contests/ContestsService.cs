namespace OnlineCodingCompetition.Services.Contests;

using Microsoft.EntityFrameworkCore;
using OnlineCodingCompetition.Data;
using OnlineCodingCompetition.Data.Common;
using OnlineCodingCompetition.Data.Entities;
using OnlineCodingCompetition.Data.Enums;
using OnlineCodingCompetition.Services.Common;

public class ContestsService : IContestsService
{
    private readonly ApplicationDbContext dbContext;
    private readonly IDateTimeProvider clock;

    public ContestsService(ApplicationDbContext dbContext, IDateTimeProvider clock)
    {
        this.dbContext = dbContext;
        this.clock = clock;
    }

    public async Task<IReadOnlyList<ContestSummary>> GetPublishedAsync()
    {
        var now = this.clock.UtcNow;
        var contests = await this.dbContext.Contests
            .AsNoTracking()
            .Where(c => c.IsPublished)
            .OrderByDescending(c => c.StartTime)
            .Select(c => new
            {
                c.Id, c.Title, c.RegistrationStart, c.RegistrationEnd, c.StartTime, c.EndTime, c.ScoringType,
                Participants = c.Participants.Count,
                Problems = c.Problems.Count,
            })
            .ToListAsync();

        return contests
            .Select(c => new ContestSummary(
                c.Id, c.Title, c.RegistrationStart, c.RegistrationEnd, c.StartTime, c.EndTime,
                ContestStatusCalculator.Calculate(true, c.RegistrationStart, c.RegistrationEnd, c.StartTime, c.EndTime, now),
                c.ScoringType, c.Participants, c.Problems))
            .ToList();
    }

    public async Task<ContestDetails?> GetDetailsAsync(int id, string? userId, bool isAdmin)
    {
        var contest = await this.dbContext.Contests
            .AsNoTracking()
            .Include(c => c.Creator)
            .FirstOrDefaultAsync(c => c.Id == id);

        var canManage = contest != null && CanManage(contest, userId, isAdmin);
        if (contest == null || (!contest.IsPublished && !canManage))
        {
            return null;
        }

        var now = this.clock.UtcNow;
        var status = ContestStatusCalculator.Calculate(contest, now);
        var participantsCount = await this.dbContext.ContestParticipants.CountAsync(p => p.ContestId == id);
        var isRegistered = userId != null &&
            await this.dbContext.ContestParticipants.AnyAsync(p => p.ContestId == id && p.UserId == userId);

        string? blockedReason;
        if (userId == null)
        {
            blockedReason = "Влезте в профила си, за да се запишете.";
        }
        else
        {
            var grade = await this.dbContext.Users.Where(u => u.Id == userId).Select(u => u.Grade).FirstOrDefaultAsync();
            blockedReason = isRegistered ? null : RegistrationRules.Check(contest, grade, false, participantsCount, now);
        }

        var problemsVisible = canManage || status == ContestStatus.Finished || (status == ContestStatus.Running && isRegistered);
        string? hiddenReason = null;
        if (!problemsVisible)
        {
            hiddenReason = status == ContestStatus.Running
                ? "Задачите се виждат само от записаните участници."
                : "Задачите ще се видят при старта на състезанието.";
        }

        return new ContestDetails
        {
            Id = contest.Id,
            Title = contest.Title,
            Description = contest.Description,
            RegistrationStart = contest.RegistrationStart,
            RegistrationEnd = contest.RegistrationEnd,
            StartTime = contest.StartTime,
            EndTime = contest.EndTime,
            ScoringType = contest.ScoringType,
            MinGrade = contest.MinGrade,
            MaxGrade = contest.MaxGrade,
            MaxParticipants = contest.MaxParticipants,
            ParticipantsCount = participantsCount,
            CreatorName = $"{contest.Creator.FirstName} {contest.Creator.LastName}",
            Status = status,
            IsRegistered = isRegistered,
            CanRegister = !isRegistered && blockedReason == null,
            RegistrationBlockedReason = blockedReason,
            ProblemsVisible = problemsVisible,
            ProblemsHiddenReason = hiddenReason,
            Problems = problemsVisible ? await this.GetProblemsAsync(id, userId) : Array.Empty<ProblemSummary>(),
            CanManage = canManage,
        };
    }

    public async Task<IReadOnlyList<ManagedContest>> GetManagedAsync(string userId, bool isAdmin)
    {
        var now = this.clock.UtcNow;
        var contests = await this.dbContext.Contests
            .AsNoTracking()
            .Where(c => isAdmin || c.CreatorId == userId)
            .OrderByDescending(c => c.StartTime)
            .Select(c => new
            {
                Contest = c,
                CreatorName = c.Creator.FirstName + " " + c.Creator.LastName,
                Problems = c.Problems.Count,
                Participants = c.Participants.Count,
                Submissions = this.dbContext.Submissions.Count(s => s.Problem.ContestId == c.Id),
            })
            .ToListAsync();

        return contests
            .Select(x => new ManagedContest(
                x.Contest.Id, x.Contest.Title, ContestStatusCalculator.Calculate(x.Contest, now), x.Contest.StartTime,
                x.Contest.EndTime, x.Problems, x.Participants, x.Submissions, x.CreatorName))
            .ToList();
    }

    public async Task<ServiceResult<ContestManagePage>> GetManagePageAsync(int id, string userId, bool isAdmin)
    {
        var contest = await this.dbContext.Contests.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id);
        if (contest == null)
        {
            return ServiceResult<ContestManagePage>.NotFound("Състезанието не е намерено.");
        }

        if (!CanManage(contest, userId, isAdmin))
        {
            return ServiceResult<ContestManagePage>.Forbidden();
        }

        var problems = await this.dbContext.Problems
            .AsNoTracking()
            .Where(p => p.ContestId == id)
            .OrderBy(p => p.OrderIndex)
            .Select(p => new
            {
                p.Id,
                p.Title,
                Tests = p.TestCases.Count,
                MaxPoints = p.TestCases.Sum(t => t.Points),
                Submissions = p.Submissions.Count,
                Accepted = p.Submissions.Count(s => s.Status == SubmissionStatus.Accepted),
                SolvedBy = p.Submissions.Where(s => s.Status == SubmissionStatus.Accepted).Select(s => s.UserId).Distinct().Count(),
            })
            .ToListAsync();

        var participants = await this.dbContext.ContestParticipants
            .AsNoTracking()
            .Where(p => p.ContestId == id)
            .OrderBy(p => p.User.LastName).ThenBy(p => p.User.FirstName)
            .Select(p => new ManagedParticipant(
                p.UserId,
                p.User.FirstName + " " + p.User.LastName,
                p.User.Email!,
                p.User.School != null ? p.User.School.Name + ", " + p.User.School.City : null,
                p.Grade,
                p.RegisteredOn))
            .ToListAsync();

        return ServiceResult<ContestManagePage>.Success(new ContestManagePage(
            contest.Id,
            contest.Title,
            ContestStatusCalculator.Calculate(contest, this.clock.UtcNow),
            contest.StartTime,
            contest.EndTime,
            problems.Select((p, i) => new ManagedProblem(
                p.Id, ProblemLabels.ForPosition(i), p.Title, p.Tests, p.MaxPoints, p.Submissions, p.Accepted, p.SolvedBy)).ToList(),
            participants,
            problems.Sum(p => p.Submissions)));
    }

    public async Task<ServiceResult<ContestInput>> GetForEditAsync(int id, string userId, bool isAdmin)
    {
        var contest = await this.dbContext.Contests.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id);
        if (contest == null)
        {
            return ServiceResult<ContestInput>.NotFound("Състезанието не е намерено.");
        }

        if (!CanManage(contest, userId, isAdmin))
        {
            return ServiceResult<ContestInput>.Forbidden();
        }

        return ServiceResult<ContestInput>.Success(new ContestInput
        {
            Title = contest.Title,
            Description = contest.Description,
            RegistrationStart = contest.RegistrationStart,
            RegistrationEnd = contest.RegistrationEnd,
            StartTime = contest.StartTime,
            EndTime = contest.EndTime,
            ScoringType = contest.ScoringType,
            MinGrade = contest.MinGrade,
            MaxGrade = contest.MaxGrade,
            MaxParticipants = contest.MaxParticipants,
            IsPublished = contest.IsPublished,
        });
    }

    public async Task<ServiceResult<int>> CreateAsync(ContestInput input, string creatorId)
    {
        var error = Validate(input);
        if (error != null)
        {
            return ServiceResult<int>.Invalid(error);
        }

        var contest = new Contest { CreatorId = creatorId, CreatedOn = this.clock.UtcNow };
        Map(input, contest);
        this.dbContext.Contests.Add(contest);
        await this.dbContext.SaveChangesAsync();

        return ServiceResult<int>.Success(contest.Id);
    }

    public async Task<ServiceResult> UpdateAsync(int id, ContestInput input, string userId, bool isAdmin)
    {
        var contest = await this.dbContext.Contests.FirstOrDefaultAsync(c => c.Id == id);
        if (contest == null)
        {
            return ServiceResult.NotFound("Състезанието не е намерено.");
        }

        if (!CanManage(contest, userId, isAdmin))
        {
            return ServiceResult.Forbidden();
        }

        var error = Validate(input);
        if (error != null)
        {
            return ServiceResult.Invalid(error);
        }

        Map(input, contest);
        await this.dbContext.SaveChangesAsync();
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> DeleteAsync(int id, string userId, bool isAdmin)
    {
        var contest = await this.dbContext.Contests.FirstOrDefaultAsync(c => c.Id == id);
        if (contest == null)
        {
            return ServiceResult.NotFound("Състезанието не е намерено.");
        }

        if (!CanManage(contest, userId, isAdmin))
        {
            return ServiceResult.Forbidden();
        }

        if (await this.dbContext.Submissions.AnyAsync(s => s.Problem.ContestId == id))
        {
            return ServiceResult.Invalid("Състезанието има изпратени решения и не може да се изтрие. Може да го скриете, като махнете „Публикувано“.");
        }

        this.dbContext.Contests.Remove(contest);
        await this.dbContext.SaveChangesAsync();
        return ServiceResult.Success();
    }

    /// <summary>Организаторът управлява своите състезания, администраторът – всички.</summary>
    internal static bool CanManage(Contest contest, string? userId, bool isAdmin) =>
        isAdmin || (userId != null && contest.CreatorId == userId);

    /// <summary>Проверява датите и ограниченията; връща текста на грешката или null.</summary>
    internal static string? Validate(ContestInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Title))
        {
            return "Въведете име на състезанието.";
        }

        if (input.RegistrationStart >= input.RegistrationEnd)
        {
            return "Краят на записването трябва да е след началото му.";
        }

        if (input.RegistrationEnd > input.StartTime)
        {
            return "Записването трябва да приключи преди старта на състезанието.";
        }

        if (input.StartTime >= input.EndTime)
        {
            return "Краят на състезанието трябва да е след началото му.";
        }

        if (input.MinGrade is < DataConstants.MinGrade or > DataConstants.MaxGrade ||
            input.MaxGrade is < DataConstants.MinGrade or > DataConstants.MaxGrade)
        {
            return "Класът трябва да е от 1 до 12.";
        }

        if (input.MinGrade.HasValue && input.MaxGrade.HasValue && input.MinGrade > input.MaxGrade)
        {
            return "Най-ниският клас не може да е по-голям от най-високия.";
        }

        if (input.MaxParticipants is <= 0)
        {
            return "Броят места трябва да е положително число.";
        }

        return null;
    }

    private static void Map(ContestInput input, Contest contest)
    {
        contest.Title = input.Title.Trim();
        contest.Description = input.Description.Trim();
        contest.RegistrationStart = input.RegistrationStart;
        contest.RegistrationEnd = input.RegistrationEnd;
        contest.StartTime = input.StartTime;
        contest.EndTime = input.EndTime;
        contest.ScoringType = input.ScoringType;
        contest.MinGrade = input.MinGrade;
        contest.MaxGrade = input.MaxGrade;
        contest.MaxParticipants = input.MaxParticipants;
        contest.IsPublished = input.IsPublished;
    }

    private async Task<IReadOnlyList<ProblemSummary>> GetProblemsAsync(int contestId, string? userId)
    {
        var problems = await this.dbContext.Problems
            .AsNoTracking()
            .Where(p => p.ContestId == contestId)
            .OrderBy(p => p.OrderIndex)
            .Select(p => new { p.Id, p.Title, MaxPoints = p.TestCases.Sum(t => t.Points) })
            .ToListAsync();

        var best = userId == null
            ? new Dictionary<int, int>()
            : await this.dbContext.Submissions
                .Where(s => s.UserId == userId && s.Problem.ContestId == contestId && s.Points != null)
                .GroupBy(s => s.ProblemId)
                .Select(g => new { ProblemId = g.Key, Best = g.Max(s => s.Points!.Value) })
                .ToDictionaryAsync(x => x.ProblemId, x => x.Best);

        return problems
            .Select((p, i) => new ProblemSummary(
                p.Id, ProblemLabels.ForPosition(i), p.Title, p.MaxPoints, best.TryGetValue(p.Id, out var b) ? b : null))
            .ToList();
    }
}
