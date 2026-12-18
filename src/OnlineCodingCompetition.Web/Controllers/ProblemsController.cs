namespace OnlineCodingCompetition.Web.Controllers;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OnlineCodingCompetition.Services.Common;
using OnlineCodingCompetition.Services.Problems;
using OnlineCodingCompetition.Services.Submissions;
using OnlineCodingCompetition.Web.Infrastructure;
using OnlineCodingCompetition.Web.Models;

public class ProblemsController : AppControllerBase
{
    private readonly IProblemsService problems;
    private readonly ISubmissionsService submissions;

    public ProblemsController(IProblemsService problems, ISubmissionsService submissions)
    {
        this.problems = problems;
        this.submissions = submissions;
    }

    public async Task<IActionResult> Details(int id)
    {
        var result = await this.problems.GetPageAsync(id, this.OptionalUserId, this.IsAdmin);
        if (!result.Succeeded)
        {
            return this.ProblemFailure(result);
        }

        var page = result.Value!;
        var form = new SubmitSolutionModel { ProblemId = id, LanguageId = page.Languages.FirstOrDefault()?.Id };
        return this.View(new ProblemDetailsViewModel(page, form));
    }

    [HttpPost]
    [Authorize]
    public async Task<IActionResult> Submit([Bind(Prefix = "Form")] SubmitSolutionModel form)
    {
        if (!this.ModelState.IsValid)
        {
            var page = await this.problems.GetPageAsync(form.ProblemId, this.UserId, this.IsAdmin);
            return page.Succeeded ? this.View(nameof(this.Details), new ProblemDetailsViewModel(page.Value!, form)) : this.ProblemFailure(page);
        }

        var result = await this.submissions.SubmitAsync(form.ProblemId, form.LanguageId!.Value, form.SourceCode, this.UserId, this.IsAdmin);
        if (!result.Succeeded)
        {
            this.Error(result.Error!);
            return result.ErrorKind == ServiceErrorKind.NotFound
                ? this.NotFound()
                : this.RedirectToAction(nameof(this.Details), new { id = form.ProblemId });
        }

        this.Success("Решението е изпратено и чака проверка.");
        return this.RedirectToAction("Details", "Submissions", new { id = result.Value });
    }

    /// <summary>Скрита задача (напр. преди старта) води към състезанието със съобщение защо.</summary>
    private IActionResult ProblemFailure(ServiceResult result)
    {
        if (result.ErrorKind == ServiceErrorKind.Forbidden)
        {
            this.Error(result.Error!);
            return this.RedirectToAction("Index", "Contests");
        }

        return this.NotFound();
    }
}
