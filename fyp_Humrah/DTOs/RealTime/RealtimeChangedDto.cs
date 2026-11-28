namespace fyp_Humrah.DTOs.RealTime
{
    // DTO: server se client tak jane wala chhota message.
    // Is mein GPS, fare, booking ID ya doosre user ka data nahi.
    public class RealtimeChangedDto
    {
        // Kis screen ka latest data dobara lena hai.
        public string Resource { get; set; } = "";

        // Server ka UTC waqt; yeh guaranteed sequence number nahi.
        public DateTimeOffset ServerTime { get; set; }
    }
}
