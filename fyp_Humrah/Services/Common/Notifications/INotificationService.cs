using fyp_Humrah.DTOs.Notifications;

namespace fyp_Humrah.Services.Common.Notifications
{
    public interface INotificationService
    {
        // Outbox row business transaction mein add karna.
        // Caller SaveChanges aur Commit karega; yahan send nahi hoga.
        Task EnqueueAsync(CreateNotificationDto input);
        Task<NotificationPageDto> GetAsync(int userId,
            int? beforeId = null, int take = 30);
        Task<NotificationDto> GetByIdAsync(int userId, int id);
        Task<int> GetUnreadCountAsync(int userId);
        Task AcknowledgeAsync(int userId, int id);
        Task MarkReadAsync(int userId, int id);
        Task MarkAllReadAsync(int userId);
    }
}
