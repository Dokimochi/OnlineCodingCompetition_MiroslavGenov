namespace OnlineCodingCompetition.Web.Controllers;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OnlineCodingCompetition.Data.Common;
using OnlineCodingCompetition.Services.Submissions;
using OnlineCodingCompetition.Web.Infrastructure;

[Authorize]
public class SubmissionsController : AppControllerBase
{
    private readonly ISubmissionsService submissions;

    public SubmissionsController(ISubmissionsService submissions)
    {
        this.submissions = submissions;
    }

    public async Task<IActionResult> Index() => this.View(await this.submissions.GetForUserAsync(this.UserId));

    public async Task<IActionResult> Details(int id)
    {
        var result = await this.submissions.GetDetailsAsync(id, this.UserId, this.IsAdmin);
        return result.Succeeded ? this.View(result.Value) : this.NotFound();
    }

    /// <summary>Състоянието на решението; страницата го проверява, докато проверката не приключи.</summary>
    [HttpGet]
    public async Task<IActionResult> Status(int id)
    {
        var result = await this.submissions.GetStatusAsync(id, this.UserId, this.IsAdmin);
        if (!result.Succeeded)
        {
            return this.NotFound();
        }

        var status = result.Value!;
        return this.Json(new { status = status.Status.ToString(), text = status.Status.ToText(), points = status.Points, isFinal = status.IsFinal });
    }
}
