namespace OnlineCodingCompetition.Web.Controllers;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OnlineCodingCompetition.Data.Common;
using OnlineCodingCompetition.Services.Common;
using OnlineCodingCompetition.Services.Contests;
using OnlineCodingCompetition.Services.Problems;
using OnlineCodingCompetition.Services.Submissions;
using OnlineCodingCompetition.Web.Infrastructure;
using OnlineCodingCompetition.Web.Models;

/// <summary>Управление на състезания, задачи и тестове и наблюдение на проверките (организатор и администратор).</summary>
[Authorize(Roles = RoleNames.Organizer + "," + RoleNames.Administrator)]
public class ManageController : AppControllerBase
{
    private readonly IContestsService contests;
    private readonly IProblemsService problems;
    private readonly ISubmissionsService submissions;
    private readonly AppTime time;

    public ManageController(IContestsService contests, IProblemsService problems, ISubmissionsService submissions, AppTime time)
    {
        this.contests = contests;
        this.problems = problems;
        this.submissions = submissions;
        this.time = time;
    }

    public async Task<IActionResult> Index() => this.View(await this.contests.GetManagedAsync(this.UserId, this.IsAdmin));

    // ----- Състезания -----
    public IActionResult Create()
    {
        // Предложени дати: записване от сега за 7 дни, състезание 4 часа след това.
        var now = this.time.ToLocal(DateTime.UtcNow);
        var start = now.Date.AddDays(8).AddHours(9);
        return this.View("ContestForm", new ContestFormModel
        {
            RegistrationStart = now.Date.AddHours(now.Hour + 1),
            RegistrationEnd = start.AddDays(-1),
            StartTime = start,
            EndTime = start.AddHours(4),
        });
    }

    [HttpPost]
    public async Task<IActionResult> Create(ContestFormModel form)
    {
        if (!this.ModelState.IsValid)
        {
            return this.View("ContestForm", form);
        }

        var result = await this.contests.CreateAsync(this.ToInput(form), this.UserId);
        if (!result.Succeeded)
        {
            this.ModelState.AddModelError(string.Empty, result.Error!);
            return this.View("ContestForm", form);
        }

        this.Success("Състезанието е създадено. Добавете задачи.");
        return this.RedirectToAction(nameof(this.Contest), new { id = result.Value });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var result = await this.contests.GetForEditAsync(id, this.UserId, this.IsAdmin);
        if (!result.Succeeded)
        {
            return this.Failure(result);
        }

        var input = result.Value!;
        return this.View("ContestForm", new ContestFormModel
        {
            Id = id,
            Title = input.Title,
            Description = input.Description,
            RegistrationStart = this.time.ToLocal(input.RegistrationStart),
            RegistrationEnd = this.time.ToLocal(input.RegistrationEnd),
            StartTime = this.time.ToLocal(input.StartTime),
            EndTime = this.time.ToLocal(input.EndTime),
            ScoringType = input.ScoringType,
            MinGrade = input.MinGrade,
            MaxGrade = input.MaxGrade,
            MaxParticipants = input.MaxParticipants,
            IsPublished = input.IsPublished,
        });
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, ContestFormModel form)
    {
        form.Id = id;
        if (!this.ModelState.IsValid)
        {
            return this.View("ContestForm", form);
        }

        var result = await this.contests.UpdateAsync(id, this.ToInput(form), this.UserId, this.IsAdmin);
        if (!result.Succeeded)
        {
            if (result.ErrorKind != ServiceErrorKind.Validation)
            {
                return this.Failure(result);
            }

            this.ModelState.AddModelError(string.Empty, result.Error!);
            return this.View("ContestForm", form);
        }

        this.Success("Промените са запазени.");
        return this.RedirectToAction(nameof(this.Contest), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await this.contests.DeleteAsync(id, this.UserId, this.IsAdmin);
        if (!result.Succeeded)
        {
            return this.Failure(result, () => this.RedirectToAction(nameof(this.Contest), new { id }));
        }

        this.Success("Състезанието е изтрито.");
        return this.RedirectToAction(nameof(this.Index));
    }

    public async Task<IActionResult> Contest(int id)
    {
        var result = await this.contests.GetManagePageAsync(id, this.UserId, this.IsAdmin);
        return result.Succeeded ? this.View(result.Value) : this.Failure(result);
    }

    // ----- Задачи -----
    public async Task<IActionResult> CreateProblem(int contestId)
    {
        var contest = await this.problems.GetContestTitleForManageAsync(contestId, this.UserId, this.IsAdmin);
        if (!contest.Succeeded)
        {
            return this.Failure(contest);
        }

        return this.View("ProblemForm", new ProblemFormModel { ContestId = contestId, ContestTitle = contest.Value! });
    }

    [HttpPost]
    public async Task<IActionResult> CreateProblem(ProblemFormModel form)
    {
        if (!this.ModelState.IsValid)
        {
            return this.View("ProblemForm", form);
        }

        var result = await this.problems.CreateAsync(form.ContestId, ToInput(form), this.UserId, this.IsAdmin);
        if (!result.Succeeded)
        {
            if (result.ErrorKind != ServiceErrorKind.Validation)
            {
                return this.Failure(result);
            }

            this.ModelState.AddModelError(string.Empty, result.Error!);
            return this.View("ProblemForm", form);
        }

        this.Success("Задачата е създадена. Добавете тестове.");
        return this.RedirectToAction(nameof(this.Tests), new { id = result.Value });
    }

    public async Task<IActionResult> EditProblem(int id)
    {
        var result = await this.problems.GetForEditAsync(id, this.UserId, this.IsAdmin);
        if (!result.Succeeded)
        {
            return this.Failure(result);
        }

        var data = result.Value!;
        return this.View("ProblemForm", new ProblemFormModel
        {
            Id = id,
            ContestId = data.ContestId,
            ContestTitle = data.ContestTitle,
            Title = data.Input.Title,
            Statement = data.Input.Statement,
            TimeLimitMs = data.Input.TimeLimitMs,
            MemoryLimitMb = data.Input.MemoryLimitMb,
            CheckerType = data.Input.CheckerType,
        });
    }

    [HttpPost]
    public async Task<IActionResult> EditProblem(int id, ProblemFormModel form)
    {
        form.Id = id;
        if (!this.ModelState.IsValid)
        {
            return this.View("ProblemForm", form);
        }

        var result = await this.problems.UpdateAsync(id, ToInput(form), this.UserId, this.IsAdmin);
        if (!result.Succeeded)
        {
            if (result.ErrorKind != ServiceErrorKind.Validation)
            {
                return this.Failure(result);
            }

            this.ModelState.AddModelError(string.Empty, result.Error!);
            return this.View("ProblemForm", form);
        }

        this.Success("Задачата е запазена.");
        return this.RedirectToAction(nameof(this.Contest), new { id = form.ContestId });
    }

    [HttpPost]
    public async Task<IActionResult> DeleteProblem(int id, int contestId)
    {
        var result = await this.problems.DeleteAsync(id, this.UserId, this.IsAdmin);
        if (result.Succeeded)
        {
            this.Success("Задачата е изтрита.");
        }
        else if (result.ErrorKind == ServiceErrorKind.Validation)
        {
            this.Error(result.Error!);
        }
        else
        {
            return this.Failure(result);
        }

        return this.RedirectToAction(nameof(this.Contest), new { id = contestId });
    }

    // ----- Тестове -----
    public async Task<IActionResult> Tests(int id)
    {
        var result = await this.problems.GetTestsAsync(id, this.UserId, this.IsAdmin);
        return result.Succeeded ? this.View(new ProblemTestsViewModel(result.Value!, new TestCaseFormModel())) : this.Failure(result);
    }

    [HttpPost]
    public async Task<IActionResult> AddTest(int id, [Bind(Prefix = "Form")] TestCaseFormModel form)
    {
        if (!this.ModelState.IsValid)
        {
            var page = await this.problems.GetTestsAsync(id, this.UserId, this.IsAdmin);
            return page.Succeeded ? this.View(nameof(this.Tests), new ProblemTestsViewModel(page.Value!, form)) : this.Failure(page);
        }

        var result = await this.problems.AddTestAsync(id, new TestCaseInput
        {
            Input = form.Input ?? string.Empty,
            ExpectedOutput = form.ExpectedOutput,
            Points = form.Points,
            IsSample = form.IsSample,
        }, this.UserId, this.IsAdmin);

        if (!result.Succeeded)
        {
            return this.Failure(result, () => this.RedirectToAction(nameof(this.Tests), new { id }));
        }

        this.Success("Тестът е добавен.");
        return this.RedirectToAction(nameof(this.Tests), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> DeleteTest(int testId)
    {
        var result = await this.problems.DeleteTestAsync(testId, this.UserId, this.IsAdmin);
        if (!result.Succeeded)
        {
            return this.Failure(result);
        }

        this.Success("Тестът е изтрит. Ако вече има решения, проверете ги отново.");
        return this.RedirectToAction(nameof(this.Tests), new { id = result.Value });
    }

    // ----- Наблюдение на проверките -----
    public async Task<IActionResult> Submissions() => this.View(await this.submissions.GetMonitoringAsync(this.UserId, this.IsAdmin));

    [HttpPost]
    public async Task<IActionResult> Rejudge(int id, string? returnUrl)
    {
        var result = await this.submissions.RejudgeAsync(id, this.UserId, this.IsAdmin);
        if (result.Succeeded)
        {
            this.Success("Решението е върнато в опашката за проверка.");
        }
        else if (result.ErrorKind == ServiceErrorKind.Validation)
        {
            this.Error(result.Error!);
        }
        else
        {
            return this.Failure(result);
        }

        return this.Url.IsLocalUrl(returnUrl) ? this.LocalRedirect(returnUrl) : this.RedirectToAction(nameof(this.Submissions));
    }

    private static ProblemInput ToInput(ProblemFormModel form) => new()
    {
        Title = form.Title,
        Statement = form.Statement,
        TimeLimitMs = form.TimeLimitMs,
        MemoryLimitMb = form.MemoryLimitMb,
        CheckerType = form.CheckerType,
    };

    private ContestInput ToInput(ContestFormModel form) => new()
    {
        Title = form.Title,
        Description = form.Description,
        RegistrationStart = this.time.ToUtc(form.RegistrationStart),
        RegistrationEnd = this.time.ToUtc(form.RegistrationEnd),
        StartTime = this.time.ToUtc(form.StartTime),
        EndTime = this.time.ToUtc(form.EndTime),
        ScoringType = form.ScoringType,
        MinGrade = (byte?)form.MinGrade,
        MaxGrade = (byte?)form.MaxGrade,
        MaxParticipants = form.MaxParticipants,
        IsPublished = form.IsPublished,
    };
}
