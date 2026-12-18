namespace OnlineCodingCompetition.Services.Submissions;

using OnlineCodingCompetition.Services.Common;

public interface ISubmissionsService
{
    /// <summary>Записва решението в опашката за проверка; връща Id на решението.</summary>
    Task<ServiceResult<int>> SubmitAsync(int problemId, int languageId, string sourceCode, string userId, bool isAdmin);

    Task<IReadOnlyList<SubmissionSummary>> GetForUserAsync(string userId, int? problemId = null, int take = 100);

    Task<ServiceResult<SubmissionDetails>> GetDetailsAsync(int id, string userId, bool isAdmin);

    Task<ServiceResult<SubmissionStatusInfo>> GetStatusAsync(int id, string userId, bool isAdmin);

    /// <summary>Последните решения в състезанията, които потребителят управлява.</summary>
    Task<MonitoringPage> GetMonitoringAsync(string userId, bool isAdmin, int take = 100);

    /// <summary>Връща решението в опашката за нова проверка.</summary>
    Task<ServiceResult> RejudgeAsync(int id, string userId, bool isAdmin);
}
