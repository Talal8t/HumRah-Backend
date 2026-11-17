using System;
using System.Collections.Generic;

namespace fyp_Humrah.Models;

public partial class Stopover
{
    public int StopoverId { get; set; }

    public int? RideShareId { get; set; }

    public int? BookingId { get; set; }

    public string? LocationName { get; set; }

    public decimal? Latitude { get; set; }

    public decimal? Longitude { get; set; }

    public int? StopOrder { get; set; }

    public decimal? RouteKm { get; set; }

    public string? StopType { get; set; }

    public DateTime? EstimatedArrivalTime { get; set; }

    public virtual RideBooking? RideBooking { get; set; }

    public virtual RideShare? RideShare { get; set; }
}
