namespace OnlineCodingCompetition.Web.Models;

using OnlineCodingCompetition.Services.Contests;
using OnlineCodingCompetition.Services.Problems;
using OnlineCodingCompetition.Services.Submissions;

/// <summary>Началната страница.</summary>
public record HomeViewModel(
    IReadOnlyList<ContestSummary> Running,
    IReadOnlyList<ContestSummary> Upcoming,
    IReadOnlyList<ContestSummary> Finished);

/// <summary>Страницата на задачата с формата за решение.</summary>
public record ProblemDetailsViewModel(ProblemPage Problem, SubmitSolutionModel Form);

/// <summary>Тестовете на задачата и формата за нов тест.</summary>
public record ProblemTestsViewModel(ProblemTestsPage Page, TestCaseFormModel Form);

/// <summary>Страница за грешка с HTTP код.</summary>
public record StatusCodeViewModel(int Code, string Title, string Message);
