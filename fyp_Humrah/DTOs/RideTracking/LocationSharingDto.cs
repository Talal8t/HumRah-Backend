using System.ComponentModel.DataAnnotations;

namespace fyp_Humrah.DTOs.RideTracking
{
    public class LocationSharingDto
    {
        // Driver ke liye null
        // Rider ke liye apni booking ID
        public int? BookingId { get; set; }

        // User ki explicit location sharing permission
        [Required]
        public bool? Enabled { get; set; }
    }
}
