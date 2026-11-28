using System.ComponentModel.DataAnnotations;

namespace fyp_Humrah.DTOs.DriverRide
{
    public class UpdateRideRequestDto
        : PublishRideRequestDto
    {
        // Purani ride ka concurrency token
        [Required]
        public byte[] RowVersion { get; set; }
            = Array.Empty<byte>();
    }

    public class CancelRideRequestDto
    {
        // Ride cancel karne se pehle version check karna
        [Required]
        public byte[] RowVersion { get; set; }
            = Array.Empty<byte>();
    }
}