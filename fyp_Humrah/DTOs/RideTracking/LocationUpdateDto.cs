using System.ComponentModel.DataAnnotations;

namespace fyp_Humrah.DTOs.RideTracking
{
    public class LocationUpdateDto
    {
        // Driver ke liye null aur rider ke liye booking ID
        public int? BookingId { get; set; }

        // Mobile GPS se latitude lena
        [Required]
        [Range(-90, 90)]
        public decimal? Latitude { get; set; }

        // Mobile GPS se longitude lena
        [Required]
        [Range(-180, 180)]
        public decimal? Longitude { get; set; }

        // GPS reading ki accuracy metres mein
        [Required]
        [Range(0.1, 10000)]
        public decimal? AccuracyMeters { get; set; }

        // Driver kis direction mein move kar raha hai
        [Range(0, 359)]
        public short? HeadingDegrees { get; set; }

        // Gaari ki speed KM per hour mein
        [Range(0, 250)]
        public decimal? SpeedKmh { get; set; }

        // Mobile ne location kis waqt capture ki
        [Required]
        public DateTimeOffset? CapturedAt { get; set; }
    }
}
