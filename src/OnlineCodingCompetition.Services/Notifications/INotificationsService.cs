namespace OnlineCodingCompetition.Services.Notifications;

public record NotificationItem(int Id, string Title, string Message, string? Link, bool IsRead, DateTime CreatedOn);

public interface INotificationsService
{
    Task<IReadOnlyList<NotificationItem>> GetForUserAsync(string userId, int take = 50);

    Task<int> GetUnreadCountAsync(string userId);

    Task MarkAllAsReadAsync(string userId);
}
