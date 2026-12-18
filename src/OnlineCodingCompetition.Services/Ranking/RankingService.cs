namespace OnlineCodingCompetition.Services.Ranking;

using Microsoft.EntityFrameworkCore;
using OnlineCodingCompetition.Data;
using OnlineCodingCompetition.Data.Enums;
using OnlineCodingCompetition.Services.Common;
using OnlineCodingCompetition.Services.Contests;

/// <summary>
/// Събира данните за класирането и ги подава на стратегията на състезанието.
/// Броят се само проверените решения на записаните (недисквалифицирани) участници,
/// изпратени между началото и края на състезанието.
/// </summary>
public class RankingService : IRankingService
{
    private readonly ApplicationDbContext dbContext;
    private readonly IDateTimeProvider clock;
    private readonly ScoringStrategyFactory strategies;

    public RankingService(ApplicationDbContext dbContext, IDateTimeProvider clock, ScoringStrategyFactory strategies)
    {
        this.dbContext = dbContext;
        this.clock = clock;
        this.strategies = strategies;
    }

    public async Task<ServiceResult<RankingPage>> GetRankingAsync(int contestId, string? userId, bool isAdmin)
    {
        var contest = await this.dbContext.Contests.AsNoTracking().FirstOrDefaultAsync(c => c.Id == contestId);
        if (contest == null || (!contest.IsPublished && !ContestsService.CanManage(contest, userId, isAdmin)))
        {
            return ServiceResult<RankingPage>.NotFound("Състезанието не е намерено.");
        }

        var problems = (await this.dbContext.Problems
                .AsNoTracking()
                .Where(p => p.ContestId == contestId)
                .OrderBy(p => p.OrderIndex)
                .Select(p => new { p.Id, p.Title, MaxPoints = p.TestCases.Sum(t => t.Points) })
                .ToListAsync())
            .Select((p, i) => new RankingProblem(p.Id, ProblemLabels.ForPosition(i), p.Title, p.MaxPoints))
            .ToList();

        var participants = await this.dbContext.ContestParticipants
            .AsNoTracking()
            .Where(p => p.ContestId == contestId && !p.IsDisqualified)
            .Select(p => new RankingParticipant(
                p.UserId,
                p.User.FirstName + " " + p.User.LastName,
                p.User.School != null ? p.User.School.Name + ", " + p.User.School.City : null,
                p.Grade))
            .ToListAsync();

        var submissions = await this.dbContext.Submissions
            .AsNoTracking()
            .Where(s => s.Problem.ContestId == contestId
                        && s.Problem.Contest.Participants.Any(p => p.UserId == s.UserId && !p.IsDisqualified)
                        && s.SubmittedOn >= contest.StartTime
                        && s.SubmittedOn <= contest.EndTime
                        && s.Status != SubmissionStatus.Queued
                        && s.Status != SubmissionStatus.Running
                        && s.Status != SubmissionStatus.SystemError)
            .Select(s => new RankingSubmission(s.UserId, s.ProblemId, s.SubmittedOn, s.Status, s.Points ?? 0))
            .ToListAsync();

        var rows = this.strategies
            .Get(contest.ScoringType)
            .Rank(new RankingInput(contest.StartTime, problems, participants, submissions));

        return ServiceResult<RankingPage>.Success(new RankingPage(
            contest.Id,
            contest.Title,
            contest.ScoringType,
            ContestStatusCalculator.Calculate(contest, this.clock.UtcNow),
            problems,
            rows));
    }
}
