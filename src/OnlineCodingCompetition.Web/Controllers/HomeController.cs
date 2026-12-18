namespace OnlineCodingCompetition.Web.Controllers;

using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using OnlineCodingCompetition.Services.Contests;
using OnlineCodingCompetition.Web.Infrastructure;
using OnlineCodingCompetition.Web.Models;

public class HomeController : AppControllerBase
{
    private readonly IContestsService contests;

    public HomeController(IContestsService contests)
    {
        this.contests = contests;
    }

    public async Task<IActionResult> Index()
    {
        var all = await this.contests.GetPublishedAsync();
        return this.View(new HomeViewModel(
            all.Where(c => c.Status == ContestStatus.Running).ToList(),
            all.Where(c => c.Status is ContestStatus.Upcoming or ContestStatus.RegistrationOpen or ContestStatus.RegistrationClosed)
                .OrderBy(c => c.StartTime).ToList(),
            all.Where(c => c.Status == ContestStatus.Finished).Take(3).ToList()));
    }

    public IActionResult Privacy() => this.View();

    /// <summary>Персонализирана страница при неочаквана грешка (500).</summary>
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() =>
        this.View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? this.HttpContext.TraceIdentifier });

    /// <summary>Потребителят е влязъл, но ролята му няма достъп до страницата.</summary>
    public IActionResult AccessDenied() => this.HttpStatus(403);

    /// <summary>Персонализирани страници за 404, 403 и останалите HTTP кодове.</summary>
    [ActionName("StatusCode")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult HttpStatus(int code)
    {
        this.Response.StatusCode = code is >= 400 and < 600 ? code : 404;
        var model = code switch
        {
            404 => new StatusCodeViewModel(404, "Страницата не е намерена", "Адресът е грешен или страницата вече не съществува."),
            403 => new StatusCodeViewModel(403, "Нямате достъп", "Тази страница е само за потребители с друга роля."),
            _ => new StatusCodeViewModel(code, "Нещо се обърка", "Заявката не можа да се изпълни."),
        };

        return this.View(code == 404 ? "NotFound" : "StatusCode", model);
    }
}
