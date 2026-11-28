using System;
using System.Collections.Generic;

namespace fyp_Humrah.Models;

public partial class RideMessage
{
    public int MessageId { get; set; }

    // Purane messages NULL rahenge; nayi submission ka UUID client banata hai.
    public Guid? ClientMessageId { get; set; }

    public int? BookingId { get; set; }

    public int? RideShareId { get; set; }

    public int? SenderUserId { get; set; }

    public int? RecipientUserId { get; set; }

    public string? MessageText { get; set; }

    public DateTime? SentAt { get; set; }

    public DateTime? ReadAt { get; set; }

    public virtual User? RecipientUser { get; set; }

    public virtual RideBooking? RideBooking { get; set; }

    public virtual User? SenderUser { get; set; }
}
