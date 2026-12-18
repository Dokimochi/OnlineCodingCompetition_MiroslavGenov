namespace OnlineCodingCompetition.Services.Contests;

using OnlineCodingCompetition.Services.Common;

public interface IContestsService
{
    /// <summary>Публикуваните състезания, най-новите първи.</summary>
    Task<IReadOnlyList<ContestSummary>> GetPublishedAsync();

    /// <summary>Страницата на състезанието за даден потребител; null, ако не съществува или не се вижда.</summary>
    Task<ContestDetails?> GetDetailsAsync(int id, string? userId, bool isAdmin);

    /// <summary>Състезанията, които потребителят управлява (всички за администратор).</summary>
    Task<IReadOnlyList<ManagedContest>> GetManagedAsync(string userId, bool isAdmin);

    Task<ServiceResult<ContestManagePage>> GetManagePageAsync(int id, string userId, bool isAdmin);

    Task<ServiceResult<ContestInput>> GetForEditAsync(int id, string userId, bool isAdmin);

    Task<ServiceResult<int>> CreateAsync(ContestInput input, string creatorId);

    Task<ServiceResult> UpdateAsync(int id, ContestInput input, string userId, bool isAdmin);

    Task<ServiceResult> DeleteAsync(int id, string userId, bool isAdmin);
}
