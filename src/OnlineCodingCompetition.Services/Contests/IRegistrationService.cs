namespace OnlineCodingCompetition.Services.Contests;

using OnlineCodingCompetition.Services.Common;

public interface IRegistrationService
{
    /// <summary>Записва потребителя за състезанието, ако правилата позволяват.</summary>
    Task<ServiceResult> RegisterAsync(int contestId, string userId);
}
