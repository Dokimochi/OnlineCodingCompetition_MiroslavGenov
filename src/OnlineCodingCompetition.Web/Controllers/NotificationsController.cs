namespace OnlineCodingCompetition.Web.Controllers;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OnlineCodingCompetition.Services.Notifications;
using OnlineCodingCompetition.Web.Infrastructure;

[Authorize]
public class NotificationsController : AppControllerBase
{
    private readonly INotificationsService notifications;

    public NotificationsController(INotificationsService notifications)
    {
        this.notifications = notifications;
    }

    /// <summary>Показва известията; след това те се отбелязват като прочетени.</summary>
    public async Task<IActionResult> Index()
    {
        var items = await this.notifications.GetForUserAsync(this.UserId);
        await this.notifications.MarkAllAsReadAsync(this.UserId);
        return this.View(items);
    }
}
