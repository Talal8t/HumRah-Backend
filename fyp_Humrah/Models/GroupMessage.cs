namespace fyp_Humrah.Models
{
    public class GroupMessage
    {
        // Har message ki unique ID.
        public int GroupMessageId { get; set; }

        // Message kis group mein bheja gaya.
        public int GroupId { get; set; }

        // Message bhejne wale user ki ID.
        public int SenderUserId { get; set; }

        // Message ka actual text.
        public string MessageText { get; set; } = "";

        // Message send hone ka UTC time.
        public DateTime SentAt { get; set; }

        // Duplicate message se bachne ke liye unique ID.
        public Guid ClientMessageId { get; set; }
    }
}