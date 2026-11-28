using System.ComponentModel.DataAnnotations;

namespace fyp_Humrah.DTOs.RideRequest
{
    public class CreateRideRequestDto
    {
        // Driver ki published ride ki ID
        [Range(1, int.MaxValue)]
        public int RideShareId { get; set; }

        // Rider ke trip plan ki ID
        [Range(1, int.MaxValue)]
        public int TripPlanId { get; set; }

        // Match preview ke waqt ride ki rowversion
        [Required]
        public byte[] RideRowVersion { get; set; }
            = Array.Empty<byte>();

        // Sender ne jo journey conditions accept ki hain
        [Required]
        public Dictionary<int, bool> AcceptedPreferenceAgreement
        {
            get;
            set;
        } = new Dictionary<int, bool>();

        // Sirf rider apna maximum payable amount accept karega
        public decimal? MaximumAcceptedAmount { get; set; }
    }
}