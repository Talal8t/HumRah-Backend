using System;
using System.Collections.Generic;

namespace fyp_Humrah.Models;

public partial class RideSeat
{
    public int RideSeatId { get; set; }

    public int? RideShareId { get; set; }

    public int? SeatNumber { get; set; }

    public int? BookingId { get; set; }

    public virtual RideBooking? RideBooking { get; set; }

    public virtual RideShare? RideShare { get; set; }
}
