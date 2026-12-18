namespace OnlineCodingCompetition.Services.Problems;

using OnlineCodingCompetition.Services.Common;

public interface IProblemsService
{
    Task<ServiceResult<ProblemPage>> GetPageAsync(int id, string? userId, bool isAdmin);

    Task<ServiceResult<int>> CreateAsync(int contestId, ProblemInput input, string userId, bool isAdmin);

    Task<ServiceResult<ProblemEditData>> GetForEditAsync(int id, string userId, bool isAdmin);

    Task<ServiceResult> UpdateAsync(int id, ProblemInput input, string userId, bool isAdmin);

    /// <summary>Изтрива задачата; връща Id на състезанието.</summary>
    Task<ServiceResult<int>> DeleteAsync(int id, string userId, bool isAdmin);

    Task<ServiceResult<ProblemTestsPage>> GetTestsAsync(int problemId, string userId, bool isAdmin);

    Task<ServiceResult> AddTestAsync(int problemId, TestCaseInput input, string userId, bool isAdmin);

    /// <summary>Изтрива теста; връща Id на задачата.</summary>
    Task<ServiceResult<int>> DeleteTestAsync(int testId, string userId, bool isAdmin);

    /// <summary>Името на състезанието, ако потребителят може да го управлява.</summary>
    Task<ServiceResult<string>> GetContestTitleForManageAsync(int contestId, string userId, bool isAdmin);
}
