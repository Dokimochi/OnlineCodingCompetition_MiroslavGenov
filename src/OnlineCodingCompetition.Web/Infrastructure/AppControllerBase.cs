namespace OnlineCodingCompetition.Web.Infrastructure;

using Microsoft.AspNetCore.Mvc;
using OnlineCodingCompetition.Services.Common;

/// <summary>Общи помощни методи за контролерите.</summary>
public abstract class AppControllerBase : Controller
{
    public const string SuccessKey = "Success";
    public const string ErrorKey = "Error";

    protected string UserId => this.User.GetUserId() ?? throw new InvalidOperationException("Потребителят не е влязъл.");

    protected string? OptionalUserId => this.User.GetUserId();

    protected bool IsAdmin => this.User.IsAdmin();

    protected void Success(string message) => this.TempData[SuccessKey] = message;

    protected void Error(string message) => this.TempData[ErrorKey] = message;

    /// <summary>Превръща неуспешен резултат в 404, 403 или съобщение за грешка.</summary>
    protected IActionResult Failure(ServiceResult result, Func<IActionResult>? onValidation = null)
    {
        switch (result.ErrorKind)
        {
            case ServiceErrorKind.NotFound:
                return this.NotFound();
            case ServiceErrorKind.Forbidden:
                this.Error(result.Error ?? "Нямате права за това действие.");
                return this.Forbid();
            default:
                this.Error(result.Error ?? "Възникна грешка.");
                return onValidation?.Invoke() ?? this.RedirectToAction("Index", "Home");
        }
    }
}
