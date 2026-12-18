namespace OnlineCodingCompetition.Services.Users;

using OnlineCodingCompetition.Services.Common;

public interface IUsersService
{
    Task<IReadOnlyList<UserListItem>> GetAllAsync();

    /// <summary>Сменя ролята на потребителя (всеки има една роля).</summary>
    Task<ServiceResult> SetRoleAsync(string userId, string role, string currentUserId);

    /// <summary>Блокира или отблокира достъпа на потребителя.</summary>
    Task<ServiceResult> SetLockedAsync(string userId, bool locked, string currentUserId);

    Task<IReadOnlyList<SchoolOption>> GetSchoolsAsync();

    Task<ProfileInput?> GetProfileAsync(string userId);

    Task<ServiceResult> UpdateProfileAsync(string userId, ProfileInput input);
}
