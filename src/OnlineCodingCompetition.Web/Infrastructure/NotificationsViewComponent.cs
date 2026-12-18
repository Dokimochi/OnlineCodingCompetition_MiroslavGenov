namespace OnlineCodingCompetition.Web.Infrastructure;

using Microsoft.AspNetCore.Mvc;
using OnlineCodingCompetition.Services.Notifications;

/// <summary>Броят непрочетени известия в менюто.</summary>
public class NotificationsBadgeViewComponent : ViewComponent
{
    private readonly INotificationsService notifications;

    public NotificationsBadgeViewComponent(INotificationsService notifications)
    {
        this.notifications = notifications;
    }

    public async Task<IViewComponentResult> InvokeAsync()
    {
        var userId = this.UserClaimsPrincipal.GetUserId();
        var count = userId == null ? 0 : await this.notifications.GetUnreadCountAsync(userId);
        return this.View(count);
    }
}
