using System.ComponentModel.DataAnnotations;

namespace fyp_Humrah.DTOs.Booking
{
    public class AcceptBookingDto
    {
        // Latest preview ke waqt ride ki rowversion
        [Required]
        public byte[] RideRowVersion { get; set; }
            = Array.Empty<byte>();

        // Receiver ne jo journey conditions accept ki hain
        [Required]
        public Dictionary<int, bool> AcceptedPreferenceAgreement
        {
            get;
            set;
        } = new Dictionary<int, bool>();

        // Driver invitation accept karne par rider
        // apni maximum contribution select karega
        public decimal? MaximumAcceptedAmount { get; set; }
    }
}