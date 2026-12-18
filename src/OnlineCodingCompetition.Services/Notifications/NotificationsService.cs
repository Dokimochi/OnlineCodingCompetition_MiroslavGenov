namespace OnlineCodingCompetition.Services.Notifications;

using Microsoft.EntityFrameworkCore;
using OnlineCodingCompetition.Data;

public class NotificationsService : INotificationsService
{
    private readonly ApplicationDbContext dbContext;

    public NotificationsService(ApplicationDbContext dbContext)
    {
        this.dbContext = dbContext;
    }

    public async Task<IReadOnlyList<NotificationItem>> GetForUserAsync(string userId, int take = 50) =>
        await this.dbContext.Notifications
            .AsNoTracking()
            .Where(n => n.UserId == userId)
            .OrderByDescending(n => n.CreatedOn).ThenByDescending(n => n.Id)
            .Take(take)
            .Select(n => new NotificationItem(n.Id, n.Title, n.Message, n.Link, n.IsRead, n.CreatedOn))
            .ToListAsync();

    public Task<int> GetUnreadCountAsync(string userId) =>
        this.dbContext.Notifications.CountAsync(n => n.UserId == userId && !n.IsRead);

    public Task MarkAllAsReadAsync(string userId) =>
        this.dbContext.Notifications
            .Where(n => n.UserId == userId && !n.IsRead)
            .ExecuteUpdateAsync(s => s.SetProperty(n => n.IsRead, true));
}
