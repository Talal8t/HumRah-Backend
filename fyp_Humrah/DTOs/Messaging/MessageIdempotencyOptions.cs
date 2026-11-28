namespace fyp_Humrah.DTOs.Messaging;
public class MessageIdempotencyOptions
{
    // Sirf approved schema aur coordinated client cutover ke baad Testing mein true.
    public bool Enabled { get; set; }
}
