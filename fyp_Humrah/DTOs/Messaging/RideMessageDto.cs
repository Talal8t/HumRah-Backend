using System.ComponentModel.DataAnnotations;

namespace fyp_Humrah.DTOs.Messaging
{
    // DTO: client ko sirf zaroori input fields dena.
    // Sender aur recipient backend booking se determine karega.
    public class SendRideMessageDto
    {
        // Cutover ke baad har nayi send/retry par wohi client UUID bhejna.
        public Guid? ClientMessageId { get; set; }

        [Required]
        [StringLength(500, MinimumLength = 1)]
        public string MessageText { get; set; } = "";
    }

    // Read receipt: client batata hai kis message tak parh liya.
    // Actual read timestamp server set karega.
    public class MarkMessagesReadDto
    {
        [Range(1, int.MaxValue)]
        public int ThroughMessageId { get; set; }
    }

    public class RideMessageDto
    {
        public int MessageId { get; set; }
        public Guid? ClientMessageId { get; set; }
        public int RideShareId { get; set; }
        public int BookingId { get; set; }
        public int SenderUserId { get; set; }
        public int RecipientUserId { get; set; }
        public string MessageText { get; set; } = "";
        public DateTimeOffset? SentAt { get; set; }
        public DateTimeOffset? ReadAt { get; set; }
        // Flutter bubble ki alignment is flag se decide hogi.
        public bool IsMine { get; set; }
    }

    // Cursor pagination: poori chat aik saath load nahi karni.
    public class RideMessagePageDto
    {
        public int RideShareId { get; set; }
        public int BookingId { get; set; }
        public int OtherUserId { get; set; }
        public bool CanSend { get; set; }
        public List<RideMessageDto> Items { get; set; } = new();
        public bool HasMore { get; set; }
        public int? NextBeforeId { get; set; }
        public int? LastMessageId { get; set; }
    }

    public class ConversationDto
    {
        public int RideShareId { get; set; }
        public int BookingId { get; set; }
        public int OtherUserId { get; set; }
        public string RideStatus { get; set; } = "";
        public string BookingStatus { get; set; } = "";
        public bool CanSend { get; set; }
        public int UnreadCount { get; set; }
        public RideMessageDto? LastMessage { get; set; }
    }

    public class ConversationPageDto
    {
        public List<ConversationDto> Items { get; set; } = new();
        public int? NextBeforeBookingId { get; set; }
    }
}
