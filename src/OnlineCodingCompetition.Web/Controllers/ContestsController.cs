namespace OnlineCodingCompetition.Web.Controllers;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OnlineCodingCompetition.Data.Common;
using OnlineCodingCompetition.Services.Common;
using OnlineCodingCompetition.Services.Contests;
using OnlineCodingCompetition.Services.Ranking;
using OnlineCodingCompetition.Web.Infrastructure;

public class ContestsController : AppControllerBase
{
    private readonly IContestsService contests;
    private readonly IRegistrationService registration;
    private readonly IRankingService ranking;

    public ContestsController(IContestsService contests, IRegistrationService registration, IRankingService ranking)
    {
        this.contests = contests;
        this.registration = registration;
        this.ranking = ranking;
    }

    public async Task<IActionResult> Index() => this.View(await this.contests.GetPublishedAsync());

    public async Task<IActionResult> Details(int id)
    {
        var contest = await this.contests.GetDetailsAsync(id, this.OptionalUserId, this.IsAdmin);
        return contest == null ? this.NotFound() : this.View(contest);
    }

    [HttpPost]
    [Authorize(Roles = RoleNames.Contestant)]
    public async Task<IActionResult> Register(int id)
    {
        var result = await this.registration.RegisterAsync(id, this.UserId);
        if (result.Succeeded)
        {
            this.Success("Записахте се за състезанието.");
        }
        else if (result.ErrorKind == ServiceErrorKind.NotFound)
        {
            return this.NotFound();
        }
        else
        {
            this.Error(result.Error!);
        }

        return this.RedirectToAction(nameof(this.Details), new { id });
    }

    public async Task<IActionResult> Ranking(int id)
    {
        var result = await this.ranking.GetRankingAsync(id, this.OptionalUserId, this.IsAdmin);
        return result.Succeeded ? this.View(result.Value) : this.NotFound();
    }
}
