using System;
using System.Collections.Generic;

namespace fyp_Humrah.Models;

public partial class User
{
    public int UserId { get; set; }

    public string? FullName { get; set; }

    public string? UserName { get; set; }

    public string? Gender { get; set; }

    public string? Email { get; set; }

    public string? PasswordHash { get; set; }

    public string? PhoneNumber { get; set; }

    public string? ProfileImageUrl { get; set; }

    public string? CurrentMode { get; set; }

    public bool? DriverVerified { get; set; }

    public DateTime? CreatedAt { get; set; }

    public string? NormalizedEmail { get; set; }

    public string? NormalizedUserName { get; set; }

    public bool EmailConfirmed { get; set; }

    public bool PhoneNumberConfirmed { get; set; }

    public string? SecurityStamp { get; set; }

    public string? ConcurrencyStamp { get; set; }

    public bool LockoutEnabled { get; set; }

    public DateTimeOffset? LockoutEnd { get; set; }

    public int AccessFailedCount { get; set; }

    public virtual ICollection<DriverDocument> DriverDocuments { get; set; } = new List<DriverDocument>();

    public virtual ICollection<EmergencyContact> EmergencyContacts { get; set; } = new List<EmergencyContact>();

    public virtual ICollection<GroupInvitation> GroupInvitationReceiverUsers { get; set; } = new List<GroupInvitation>();

    public virtual ICollection<GroupInvitation> GroupInvitationSenderUsers { get; set; } = new List<GroupInvitation>();

    public virtual ICollection<GroupMember> GroupMembers { get; set; } = new List<GroupMember>();

    public virtual ICollection<IssueReport> IssueReports { get; set; } = new List<IssueReport>();

    public virtual ICollection<Notification> Notifications { get; set; } = new List<Notification>();

    public virtual ICollection<Preference> Preferences { get; set; } = new List<Preference>();

    public virtual ICollection<Rating> RatingReviewedUsers { get; set; } = new List<Rating>();

    public virtual ICollection<Rating> RatingReviewerUsers { get; set; } = new List<Rating>();

    public virtual ICollection<RideEvent> RideEvents { get; set; } = new List<RideEvent>();

    public virtual ICollection<RideGroup> RideGroups { get; set; } = new List<RideGroup>();

    public virtual ICollection<RideLiveStatus> RideLiveStatuses { get; set; } = new List<RideLiveStatus>();

    public virtual ICollection<RideMessage> RideMessageRecipientUsers { get; set; } = new List<RideMessage>();

    public virtual ICollection<RideMessage> RideMessageSenderUsers { get; set; } = new List<RideMessage>();

    public virtual ICollection<RideRequest> RideRequestInitiatedByUsers { get; set; } = new List<RideRequest>();

    public virtual ICollection<RideRequest> RideRequestRiderUsers { get; set; } = new List<RideRequest>();

    public virtual ICollection<RideShare> RideShares { get; set; } = new List<RideShare>();

    public virtual ICollection<RiderTripPlan> RiderTripPlans { get; set; } = new List<RiderTripPlan>();

    public virtual ICollection<ShareRide> ShareRides { get; set; } = new List<ShareRide>();

    public virtual ICollection<UserPreference> UserPreferences { get; set; } = new List<UserPreference>();

    public virtual ICollection<Vehicle> Vehicles { get; set; } = new List<Vehicle>();
}
