namespace OnlineCodingCompetition.Services.Ranking;

using OnlineCodingCompetition.Services.Common;

public interface IRankingService
{
    Task<ServiceResult<RankingPage>> GetRankingAsync(int contestId, string? userId, bool isAdmin);
}
