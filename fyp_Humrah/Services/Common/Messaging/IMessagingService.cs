using fyp_Humrah.DTOs.Messaging;

namespace fyp_Humrah.Services.Common.Messaging
{
    public interface IRideMessagingService
    {
        // Sirf apni booking conversations ka inbox.
        Task<ConversationPageDto> GetConversationsAsync(int userId,
            int? beforeBookingId = null, int take = 20);

        // Latest messages ya older/newer cursor page retrieve karna.
        Task<RideMessagePageDto> GetMessagesAsync(int userId,
            int rideId, int bookingId, int? beforeId = null,
            int? afterId = null, int take = 30);

        // Message aur notification aik transaction mein save karna.
        // Same sender UUID aur validated content ka retry original message return karega.
        Task<RideMessageDto> SendAsync(int userId, int rideId,
            int bookingId, SendRideMessageDto input);

        // Sirf received messages ko read mark karna.
        Task MarkReadAsync(int userId, int rideId, int bookingId,
            MarkMessagesReadDto input);
    }
}
