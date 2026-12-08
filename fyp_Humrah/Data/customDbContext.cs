using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;
using fyp_Humrah.Models;

namespace fyp_Humrah.Data;

public partial class customDbContext : DbContext
{
    public customDbContext(DbContextOptions<customDbContext> options,
        Microsoft.Extensions.Options.IOptions<fyp_Humrah.DTOs.Messaging.MessageIdempotencyOptions>? messaging = null,
        Microsoft.Extensions.Options.IOptions<fyp_Humrah.DTOs.Vehicle.VehicleManagementOptions>? vehicles = null,
        Microsoft.Extensions.Options.IOptions<fyp_Humrah.Services.Common.RideSharing.JourneyShareOptions>? sharing = null,
        Microsoft.Extensions.Options.IOptions<fyp_Humrah.DTOs.Matching.MatchingOptions>? matching = null)
        : base(options)
    {
        MessageIdempotencyEnabled = messaging?.Value.Enabled == true;
        VehicleManagementEnabled = vehicles?.Value.Enabled == true;
        JourneySharingEnabled = sharing?.Value.Enabled == true;
        IndividualRiderFlexibilityEnabled = matching?.Value.IndividualRiderFlexibilityEnabled == true;
    }
    public bool MessageIdempotencyEnabled { get; }
    public bool VehicleManagementEnabled { get; }
    public bool JourneySharingEnabled { get; }
    public bool IndividualRiderFlexibilityEnabled { get; }
    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        // Flag cache key mein hai; legacy schema missing column query nahi karegi.
        optionsBuilder.ReplaceService<Microsoft.EntityFrameworkCore.Infrastructure.IModelCacheKeyFactory, MessageModelCacheKeyFactory>();
    }

    public virtual DbSet<BookingPickupEstimate> BookingPickupEstimates { get; set; }

    public virtual DbSet<DriverDocument> DriverDocuments { get; set; }

    public virtual DbSet<EmergencyContact> EmergencyContacts { get; set; }

    public virtual DbSet<GroupInvitation> GroupInvitations { get; set; }

    public virtual DbSet<GroupMember> GroupMembers { get; set; }

    public virtual DbSet<GroupRoute> GroupRoutes { get; set; }

    public virtual DbSet<GroupRouteStop> GroupRouteStops { get; set; }

    public virtual DbSet<GroupSchedule> GroupSchedules { get; set; }

    public virtual DbSet<IssueReport> IssueReports { get; set; }

    public virtual DbSet<JourneyPreference> JourneyPreferences { get; set; }

    public virtual DbSet<Notification> Notifications { get; set; }

    public virtual DbSet<Preference> Preferences { get; set; }

    public virtual DbSet<Rating> Ratings { get; set; }

    public virtual DbSet<RideBooking> RideBookings { get; set; }
    // Group chat messages ki table access karna.
    public virtual DbSet<GroupMessage> GroupMessages { get; set; }

    public virtual DbSet<RideCostCalculation> RideCostCalculations { get; set; }

    public virtual DbSet<RideEvent> RideEvents { get; set; }

    public virtual DbSet<RideGroup> RideGroups { get; set; }

    public virtual DbSet<RideLiveStatus> RideLiveStatuses { get; set; }

    public virtual DbSet<RideMessage> RideMessages { get; set; }

    public virtual DbSet<RideRequest> RideRequests { get; set; }

    public virtual DbSet<RideSeat> RideSeats { get; set; }

    public virtual DbSet<RideShare> RideShares { get; set; }

    public virtual DbSet<RiderTripPlan> RiderTripPlans { get; set; }

    public virtual DbSet<ShareRide> ShareRides { get; set; }

    public virtual DbSet<Stopover> Stopovers { get; set; }

    public virtual DbSet<User> Users { get; set; }

    public virtual DbSet<UserPreference> UserPreferences { get; set; }

    public virtual DbSet<Vehicle> Vehicles { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<BookingPickupEstimate>(entity =>
        {
            entity.HasKey(e => e.BookingId);

            entity.ToTable("BookingPickupEstimate");

            entity.Property(e => e.BookingId).ValueGeneratedNever();
            entity.Property(e => e.DriverDistanceToPickupKm).HasColumnType("decimal(10, 3)");
            entity.Property(e => e.EstimateMethod)
                .HasMaxLength(20)
                .IsUnicode(false);
            entity.Property(e => e.RiderDistanceToPickupKm).HasColumnType("decimal(10, 3)");

            entity.HasOne(d => d.Booking).WithOne(p => p.BookingPickupEstimate)
                .HasForeignKey<BookingPickupEstimate>(d => d.BookingId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_BookingPickupEstimate_BookingId_RideBooking");
        });

        modelBuilder.Entity<DriverDocument>(entity =>
        {
            entity.HasKey(e => e.DocumentId);

            entity.ToTable("DriverDocument");

            entity.Property(e => e.DocumentNumber).HasMaxLength(100);
            entity.Property(e => e.DocumentPath).HasMaxLength(500);
            entity.Property(e => e.DocumentType)
                .HasMaxLength(30)
                .IsUnicode(false);
            entity.Property(e => e.VerificationStatus)
                .HasMaxLength(20)
                .IsUnicode(false);

            entity.HasOne(d => d.User).WithMany(p => p.DriverDocuments)
                .HasForeignKey(d => d.UserId)
                .HasConstraintName("FK_DriverDocument_UserId_User");
        });

        modelBuilder.Entity<EmergencyContact>(entity =>
        {
            entity.HasKey(e => e.ContactId);

            entity.ToTable("EmergencyContact");

            entity.Property(e => e.ContactName).HasMaxLength(100);
            entity.Property(e => e.PhoneNumber).HasMaxLength(30);
            entity.Property(e => e.Relationship).HasMaxLength(50);

            entity.HasOne(d => d.User).WithMany(p => p.EmergencyContacts)
                .HasForeignKey(d => d.UserId)
                .HasConstraintName("FK_EmergencyContact_UserId_User");
        });

        modelBuilder.Entity<GroupInvitation>(entity =>
        {
            entity.HasKey(e => e.InvitationId);

            entity.ToTable("GroupInvitation");

            entity.Property(e => e.InvitationStatus)
                .HasMaxLength(20)
                .IsUnicode(false);

            entity.HasOne(d => d.Group).WithMany(p => p.GroupInvitations)
                .HasForeignKey(d => d.GroupId)
                .HasConstraintName("FK_GroupInvitation_GroupId_RideGroup");

            entity.HasOne(d => d.ReceiverUser).WithMany(p => p.GroupInvitationReceiverUsers)
                .HasForeignKey(d => d.ReceiverUserId)
                .HasConstraintName("FK_GroupInvitation_ReceiverUserId_User");

            entity.HasOne(d => d.SenderUser).WithMany(p => p.GroupInvitationSenderUsers)
                .HasForeignKey(d => d.SenderUserId)
                .HasConstraintName("FK_GroupInvitation_SenderUserId_User");
        });

        modelBuilder.Entity<GroupMember>(entity =>
        {
            entity.Property(e => e.MembershipStatus)
                .HasMaxLength(20)
                .IsUnicode(false);

            entity.HasOne(d => d.Group).WithMany(p => p.GroupMembers)
                .HasForeignKey(d => d.GroupId)
                .HasConstraintName("FK_GroupMembers_GroupId_RideGroup");

            entity.HasOne(d => d.User).WithMany(p => p.GroupMembers)
                .HasForeignKey(d => d.UserId)
                .HasConstraintName("FK_GroupMembers_UserId_User");
        });

        modelBuilder.Entity<GroupRoute>(entity =>
        {
            entity.ToTable("GroupRoute");

            entity.HasIndex(e => new { e.GroupRouteId, e.GroupId }, "UQ_GroupRoute_GroupRouteId_GroupId").IsUnique();

            entity.Property(e => e.Destination).HasMaxLength(200);
            entity.Property(e => e.DestinationLatitude).HasColumnType("decimal(9, 6)");
            entity.Property(e => e.DestinationLongitude).HasColumnType("decimal(9, 6)");
            entity.Property(e => e.GroupId).IsRequired();
            entity.Property(e => e.Origin).HasMaxLength(200);
            entity.Property(e => e.OriginLatitude).HasColumnType("decimal(9, 6)");
            entity.Property(e => e.OriginLongitude).HasColumnType("decimal(9, 6)");
            entity.Property(e => e.RouteName).HasMaxLength(100);

            entity.HasOne(d => d.Group).WithMany(p => p.GroupRoutes)
                .HasForeignKey(d => d.GroupId)
                .HasConstraintName("FK_GroupRoute_GroupId_RideGroup");
        });

        modelBuilder.Entity<GroupRouteStop>(entity =>
        {
            entity.ToTable("GroupRouteStop");

            entity.Property(e => e.Latitude).HasColumnType("decimal(9, 6)");
            entity.Property(e => e.LocationName).HasMaxLength(200);
            entity.Property(e => e.Longitude).HasColumnType("decimal(9, 6)");

            entity.HasOne(d => d.GroupRoute).WithMany(p => p.GroupRouteStops)
                .HasForeignKey(d => d.GroupRouteId)
                .HasConstraintName("FK_GroupRouteStop_GroupRouteId_GroupRoute");
        });

        modelBuilder.Entity<GroupSchedule>(entity =>
        {
            entity.ToTable("GroupSchedule");

            entity.HasIndex(e => new { e.GroupScheduleId, e.GroupId }, "UQ_GroupSchedule_GroupScheduleId_GroupId").IsUnique();

            entity.Property(e => e.GroupId).IsRequired();

            entity.HasOne(d => d.GroupRoute).WithMany(p => p.GroupSchedules)
                .HasPrincipalKey(p => new { p.GroupRouteId, p.GroupId })
                .HasForeignKey(d => new { d.GroupRouteId, d.GroupId })
                .HasConstraintName("FK_GroupSchedule_GroupRouteId_GroupId_GroupRoute");
        });

        modelBuilder.Entity<IssueReport>(entity =>
        {
            entity.HasKey(e => e.ReportId);

            entity.ToTable("IssueReport");

            entity.Property(e => e.Description).HasMaxLength(2000);
            entity.Property(e => e.ReportStatus)
                .HasMaxLength(20)
                .IsUnicode(false);
            entity.Property(e => e.Title).HasMaxLength(150);

            entity.HasOne(d => d.ReportedByUser).WithMany(p => p.IssueReports)
                .HasForeignKey(d => d.ReportedByUserId)
                .HasConstraintName("FK_IssueReport_ReportedByUserId_User");

            entity.HasOne(d => d.RideShare).WithMany(p => p.IssueReports)
                .HasForeignKey(d => d.RideShareId)
                .HasConstraintName("FK_IssueReport_RideShareId_RideShare");

            entity.HasOne(d => d.RideBooking).WithMany(p => p.IssueReports)
                .HasPrincipalKey(p => new { p.BookingId, p.RideShareId })
                .HasForeignKey(d => new { d.BookingId, d.RideShareId })
                .HasConstraintName("FK_IssueReport_BookingId_RideShareId_RideBooking");

            entity.HasOne(d => d.RideEvent).WithMany(p => p.IssueReports)
                .HasPrincipalKey(p => new { p.EventId, p.RideShareId })
                .HasForeignKey(d => new { d.RideEventId, d.RideShareId })
                .HasConstraintName("FK_IssueReport_RideEventId_RideShareId_RideEvent");
        });

        modelBuilder.Entity<JourneyPreference>(entity =>
        {
            entity.ToTable("JourneyPreference");

            entity.HasOne(d => d.Preference).WithMany(p => p.JourneyPreferences)
                .HasForeignKey(d => d.PreferenceId)
                .HasConstraintName("FK_JourneyPreference_PreferenceId_Preference");

            entity.HasOne(d => d.RideShare).WithMany(p => p.JourneyPreferences)
                .HasForeignKey(d => d.RideShareId)
                .HasConstraintName("FK_JourneyPreference_RideShareId_RideShare");

            entity.HasOne(d => d.RiderTripPlan).WithMany(p => p.JourneyPreferences)
                .HasForeignKey(d => d.RiderTripPlanId)
                .HasConstraintName("FK_JourneyPreference_RiderTripPlanId_RiderTripPlan");
        });

        modelBuilder.Entity<Notification>(entity =>
        {
            entity.ToTable("Notification");

            entity.Property(e => e.DedupKey).HasMaxLength(160);
            entity.Property(e => e.DeliveryStatus)
                .HasMaxLength(20)
                .IsUnicode(false);
            entity.Property(e => e.Message).HasMaxLength(1000);
            entity.Property(e => e.NotificationType)
                .HasMaxLength(50)
                .IsUnicode(false);
            entity.Property(e => e.Title).HasMaxLength(150);

            entity.HasOne(d => d.RideShare).WithMany(p => p.Notifications)
                .HasForeignKey(d => d.RideShareId)
                .HasConstraintName("FK_Notification_RideShareId_RideShare");

            entity.HasOne(d => d.User).WithMany(p => p.Notifications)
                .HasForeignKey(d => d.UserId)
                .HasConstraintName("FK_Notification_UserId_User");

            entity.HasOne(d => d.RideBooking).WithMany(p => p.Notifications)
                .HasPrincipalKey(p => new { p.BookingId, p.RideShareId })
                .HasForeignKey(d => new { d.BookingId, d.RideShareId })
                .HasConstraintName("FK_Notification_BookingId_RideShareId_RideBooking");

            entity.HasOne(d => d.RideEvent).WithMany(p => p.Notifications)
                .HasPrincipalKey(p => new { p.EventId, p.RideShareId })
                .HasForeignKey(d => new { d.RideEventId, d.RideShareId })
                .HasConstraintName("FK_Notification_RideEventId_RideShareId_RideEvent");
        });

        modelBuilder.Entity<Preference>(entity =>
        {
            entity.ToTable("Preference");

            entity.Property(e => e.PreferenceCode)
                .HasMaxLength(60)
                .IsUnicode(false);
            entity.Property(e => e.PreferenceName).HasMaxLength(100);
            entity.Property(e => e.ValueType)
                .HasMaxLength(10)
                .IsUnicode(false);

            entity.HasOne(d => d.CreatedByUser).WithMany(p => p.Preferences)
                .HasForeignKey(d => d.CreatedByUserId)
                .HasConstraintName("FK_Preference_CreatedByUserId_User");
        });

        modelBuilder.Entity<Rating>(entity =>
        {
            entity.ToTable("Rating");

            entity.Property(e => e.ReviewText).HasMaxLength(1000);

            entity.HasOne(d => d.Booking).WithMany(p => p.Ratings)
                .HasForeignKey(d => d.BookingId)
                .HasConstraintName("FK_Rating_BookingId_RideBooking");

            entity.HasOne(d => d.ReviewedUser).WithMany(p => p.RatingReviewedUsers)
                .HasForeignKey(d => d.ReviewedUserId)
                .HasConstraintName("FK_Rating_ReviewedUserId_User");

            entity.HasOne(d => d.ReviewerUser).WithMany(p => p.RatingReviewerUsers)
                .HasForeignKey(d => d.ReviewerUserId)
                .HasConstraintName("FK_Rating_ReviewerUserId_User");
            entity.Property(r => r.FeedbackTagsJson).HasMaxLength(400).HasColumnType("nvarchar(400)");
        });

        modelBuilder.Entity<RideBooking>(entity =>
        {
            entity.HasKey(e => e.BookingId);

            entity.ToTable("RideBooking");

            entity.HasIndex(e => new { e.BookingId, e.RideShareId }, "UQ_RideBooking_BookingId_RideShareId").IsUnique();

            entity.HasIndex(e => new { e.BookingId, e.RideShareId, e.RiderUserId }, "UQ_RideBooking_BookingId_RideShareId_RiderUserId").IsUnique();

            entity.Property(e => e.BookingStatus)
                .HasMaxLength(20)
                .IsUnicode(false);
            entity.Property(e => e.RideShareId).IsRequired();
            entity.Property(e => e.RiderUserId).IsRequired();

            entity.HasOne(d => d.RideRequest).WithMany(p => p.RideBookings)
                .HasPrincipalKey(p => new { p.RequestId, p.RideShareId, p.RiderUserId })
                .HasForeignKey(d => new { d.RequestId, d.RideShareId, d.RiderUserId })
                .HasConstraintName("FK_RideBooking_RequestId_RideShareId_RiderUserId_RideRequest");
        });

        modelBuilder.Entity<RideCostCalculation>(entity =>
        {
            entity.HasKey(e => e.CostCalculationId);

            entity.ToTable("RideCostCalculation");

            entity.Property(e => e.CalculationStatus)
                .HasMaxLength(20)
                .IsUnicode(false);
            entity.Property(e => e.CapAdjustmentAmount).HasColumnType("decimal(12, 2)");
            entity.Property(e => e.CurrentAmount).HasColumnType("decimal(12, 2)");
            entity.Property(e => e.EligibleDetourAmount).HasColumnType("decimal(12, 2)");
            entity.Property(e => e.EstimatedAmount).HasColumnType("decimal(12, 2)");
            entity.Property(e => e.FinalAmount).HasColumnType("decimal(12, 2)");
            entity.Property(e => e.JourneyCostSnapshot).HasColumnType("decimal(12, 2)");
            entity.Property(e => e.LockedAmount).HasColumnType("decimal(12, 2)");
            entity.Property(e => e.MaximumAcceptedAmount).HasColumnType("decimal(12, 2)");
            entity.Property(e => e.PlatformFeeAmount).HasColumnType("decimal(12, 2)");
            entity.Property(e => e.RowVersion)
                .IsRowVersion()
                .IsConcurrencyToken();
            entity.Property(e => e.SharedDistanceKm).HasColumnType("decimal(10, 3)");

            entity.HasOne(d => d.Request).WithMany(p => p.RideCostCalculations)
                .HasForeignKey(d => d.RequestId)
                .HasConstraintName("FK_RideCostCalculation_RequestId_RideRequest");
        });

        modelBuilder.Entity<RideEvent>(entity =>
        {
            entity.HasKey(e => e.EventId);

            entity.ToTable("RideEvent");

            entity.HasIndex(e => new { e.EventId, e.RideShareId }, "UQ_RideEvent_EventId_RideShareId").IsUnique();

            entity.Property(e => e.EventType)
                .HasMaxLength(50)
                .IsUnicode(false);
            entity.Property(e => e.RideShareId).IsRequired();

            entity.HasOne(d => d.RideShare).WithMany(p => p.RideEvents)
                .HasForeignKey(d => d.RideShareId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_RideEvent_RideShareId_RideShare");

            entity.HasOne(d => d.User).WithMany(p => p.RideEvents)
                .HasForeignKey(d => d.UserId)
                .HasConstraintName("FK_RideEvent_UserId_User");

            entity.HasOne(d => d.RideBooking).WithMany(p => p.RideEvents)
                .HasPrincipalKey(p => new { p.BookingId, p.RideShareId })
                .HasForeignKey(d => new { d.BookingId, d.RideShareId })
                .HasConstraintName("FK_RideEvent_BookingId_RideShareId_RideBooking");
        });

        modelBuilder.Entity<RideGroup>(entity =>
        {
            entity.HasKey(e => e.GroupId);

            entity.ToTable("RideGroup");

            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.GroupName).HasMaxLength(100);

            entity.HasOne(d => d.CreatedByUser).WithMany(p => p.RideGroups)
                .HasForeignKey(d => d.CreatedByUserId)
                .HasConstraintName("FK_RideGroup_CreatedByUserId_User");
        });

        modelBuilder.Entity<RideLiveStatus>(entity =>
        {
            entity.HasKey(e => e.LiveStatusId);

            entity.ToTable("RideLiveStatus");

            entity.Property(e => e.Latitude).HasColumnType("decimal(9, 6)");
            entity.Property(e => e.LocationAccuracyMeters).HasColumnType("decimal(8, 2)");
            entity.Property(e => e.Longitude).HasColumnType("decimal(9, 6)");
            entity.Property(e => e.ParticipantRole)
                .HasMaxLength(10)
                .IsUnicode(false);
            entity.Property(e => e.RouteProgressKm).HasColumnType("decimal(10, 3)");
            entity.Property(e => e.SpeedKmh).HasColumnType("decimal(6, 2)");
            entity.Property(e => e.TravelStatus)
                .HasMaxLength(30)
                .IsUnicode(false);

            entity.HasOne(d => d.RideShare).WithMany(p => p.RideLiveStatuses)
                .HasForeignKey(d => d.RideShareId)
                .HasConstraintName("FK_RideLiveStatus_RideShareId_RideShare");

            entity.HasOne(d => d.User).WithMany(p => p.RideLiveStatuses)
                .HasForeignKey(d => d.UserId)
                .HasConstraintName("FK_RideLiveStatus_UserId_User");

            entity.HasOne(d => d.RideBooking).WithMany(p => p.RideLiveStatuses)
                .HasPrincipalKey(p => new { p.BookingId, p.RideShareId, p.RiderUserId })
                .HasForeignKey(d => new { d.BookingId, d.RideShareId, d.UserId })
                .HasConstraintName("FK_RideLiveStatus_BookingId_RideShareId_UserId_RideBooking");
        });

        modelBuilder.Entity<RideMessage>(entity =>
        {
            entity.HasKey(e => e.MessageId);

            entity.ToTable("RideMessage");
            if (MessageIdempotencyEnabled)
            {
                entity.Property(e => e.ClientMessageId).HasColumnType("uniqueidentifier");
                entity.HasIndex(e => new { e.SenderUserId, e.ClientMessageId })
                    .IsUnique().HasDatabaseName("UX_RideMessage_Sender_ClientId")
                    .HasFilter("[SenderUserId] IS NOT NULL AND [ClientMessageId] IS NOT NULL");
            }
            else entity.Ignore(e => e.ClientMessageId);

            entity.Property(e => e.MessageText).HasMaxLength(2000);

            entity.HasOne(d => d.RecipientUser).WithMany(p => p.RideMessageRecipientUsers)
                .HasForeignKey(d => d.RecipientUserId)
                .HasConstraintName("FK_RideMessage_RecipientUserId_User");

            entity.HasOne(d => d.SenderUser).WithMany(p => p.RideMessageSenderUsers)
                .HasForeignKey(d => d.SenderUserId)
                .HasConstraintName("FK_RideMessage_SenderUserId_User");

            entity.HasOne(d => d.RideBooking).WithMany(p => p.RideMessages)
                .HasPrincipalKey(p => new { p.BookingId, p.RideShareId })
                .HasForeignKey(d => new { d.BookingId, d.RideShareId })
                .HasConstraintName("FK_RideMessage_BookingId_RideShareId_RideBooking");
        });

        modelBuilder.Entity<RideRequest>(entity =>
        {
            entity.HasKey(e => e.RequestId);

            entity.ToTable("RideRequest");

            entity.HasIndex(e => new { e.RequestId, e.RideShareId, e.RiderUserId }, "UQ_RideRequest_RequestId_RideShareId_RiderUserId").IsUnique();

            entity.Property(e => e.DropoffLatitude).HasColumnType("decimal(9, 6)");
            entity.Property(e => e.DropoffLocation).HasMaxLength(200);
            entity.Property(e => e.DropoffLongitude).HasColumnType("decimal(9, 6)");
            entity.Property(e => e.DropoffRouteKm).HasColumnType("decimal(10, 3)");
            entity.Property(e => e.PickupLatitude).HasColumnType("decimal(9, 6)");
            entity.Property(e => e.PickupLocation).HasMaxLength(200);
            entity.Property(e => e.PickupLongitude).HasColumnType("decimal(9, 6)");
            entity.Property(e => e.PickupRouteKm).HasColumnType("decimal(10, 3)");
            entity.Property(e => e.RequestStatus)
                .HasMaxLength(20)
                .IsUnicode(false);
            entity.Property(e => e.RideShareId).IsRequired();
            entity.Property(e => e.RiderUserId).IsRequired();

            entity.HasOne(d => d.InitiatedByUser).WithMany(p => p.RideRequestInitiatedByUsers)
                .HasForeignKey(d => d.InitiatedByUserId)
                .HasConstraintName("FK_RideRequest_InitiatedByUserId_User");

            entity.HasOne(d => d.RideShare).WithMany(p => p.RideRequests)
                .HasForeignKey(d => d.RideShareId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_RideRequest_RideShareId_RideShare");

            entity.HasOne(d => d.RiderUser).WithMany(p => p.RideRequestRiderUsers)
                .HasForeignKey(d => d.RiderUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_RideRequest_RiderUserId_User");

            entity.HasOne(d => d.RiderTripPlan).WithMany(p => p.RideRequests)
                .HasPrincipalKey(p => new { p.TripPlanId, p.UserId })
                .HasForeignKey(d => new { d.TripPlanId, d.RiderUserId })
                .HasConstraintName("FK_RideRequest_TripPlanId_RiderUserId_RiderTripPlan");
        });

        modelBuilder.Entity<RideSeat>(entity =>
        {
            entity.ToTable("RideSeat");

            entity.HasOne(d => d.RideShare).WithMany(p => p.RideSeats)
                .HasForeignKey(d => d.RideShareId)
                .HasConstraintName("FK_RideSeat_RideShareId_RideShare");

            entity.HasOne(d => d.RideBooking).WithMany(p => p.RideSeats)
                .HasPrincipalKey(p => new { p.BookingId, p.RideShareId })
                .HasForeignKey(d => new { d.BookingId, d.RideShareId })
                .HasConstraintName("FK_RideSeat_BookingId_RideShareId_RideBooking");
        });

        modelBuilder.Entity<RideShare>(entity =>
        {
            entity.ToTable("RideShare");

            entity.Property(e => e.Destination).HasMaxLength(200);
            entity.Property(e => e.DestinationLatitude).HasColumnType("decimal(9, 6)");
            entity.Property(e => e.DestinationLongitude).HasColumnType("decimal(9, 6)");
            entity.Property(e => e.DetourToleranceKm).HasColumnType("decimal(6, 2)");
            entity.Property(e => e.JourneyCost).HasColumnType("decimal(12, 2)");
            entity.Property(e => e.Origin).HasMaxLength(200);
            entity.Property(e => e.OriginLatitude).HasColumnType("decimal(9, 6)");
            entity.Property(e => e.OriginLongitude).HasColumnType("decimal(9, 6)");
            entity.Property(e => e.RideStatus)
                .HasMaxLength(20)
                .IsUnicode(false);
            entity.Property(e => e.RouteDistanceKm).HasColumnType("decimal(10, 3)");
            entity.Property(e => e.RowVersion)
                .IsRowVersion()
                .IsConcurrencyToken();
            entity.Property(e => e.Visibility)
                .HasMaxLength(20)
                .IsUnicode(false);
            entity.Property(e => e.RideMode)
    .HasMaxLength(10)
    .IsUnicode(false);

            entity.HasOne(d => d.DriverUser).WithMany(p => p.RideShares)
                .HasForeignKey(d => d.DriverUserId)
                .HasConstraintName("FK_RideShare_DriverUserId_User");

            entity.HasOne(d => d.Group).WithMany(p => p.RideShares)
                .HasForeignKey(d => d.GroupId)
                .HasConstraintName("FK_RideShare_GroupId_RideGroup");

            entity.HasOne(d => d.GroupSchedule).WithMany(p => p.RideShares)
                .HasPrincipalKey(p => new { p.GroupScheduleId, p.GroupId })
                .HasForeignKey(d => new { d.GroupScheduleId, d.GroupId })
                .HasConstraintName("FK_RideShare_GroupScheduleId_GroupId_GroupSchedule");

            entity.HasOne(d => d.Vehicle).WithMany(p => p.RideShares)
                .HasPrincipalKey(p => new { p.VehicleId, p.UserId })
                .HasForeignKey(d => new { d.VehicleId, d.DriverUserId })
                .HasConstraintName("FK_RideShare_VehicleId_DriverUserId_Vehicle");
        });

        modelBuilder.Entity<RiderTripPlan>(entity =>
        {
            entity.HasKey(e => e.TripPlanId);

            entity.ToTable("RiderTripPlan");

            // Purani database mein column na ho toh EF isay query nahin karega.
            if (!IndividualRiderFlexibilityEnabled)
                entity.Ignore(e => e.RiderLocationFlexibilityMeters);

            entity.HasIndex(e => new { e.TripPlanId, e.UserId }, "UQ_RiderTripPlan_TripPlanId_UserId").IsUnique();

            entity.Property(e => e.Destination).HasMaxLength(200);
            entity.Property(e => e.DestinationLatitude).HasColumnType("decimal(9, 6)");
            entity.Property(e => e.DestinationLongitude).HasColumnType("decimal(9, 6)");
            entity.Property(e => e.Origin).HasMaxLength(200);
            entity.Property(e => e.OriginLatitude).HasColumnType("decimal(9, 6)");
            entity.Property(e => e.OriginLongitude).HasColumnType("decimal(9, 6)");
            entity.Property(e => e.PlanStatus)
                .HasMaxLength(20)
                .IsUnicode(false);
            entity.Property(e => e.UserId).IsRequired();
            entity.Property(e => e.TripMode)
    .HasMaxLength(10)
    .IsUnicode(false);

            entity.HasOne(d => d.User).WithMany(p => p.RiderTripPlans)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_RiderTripPlan_UserId_User");
        });

        modelBuilder.Entity<ShareRide>(entity =>
        {
            entity.ToTable("ShareRide");

            entity.Property(e => e.ShareTokenHash)
                .HasMaxLength(32)
                .IsFixedLength();

            entity.HasOne(d => d.RideShare).WithMany(p => p.ShareRides)
                .HasForeignKey(d => d.RideShareId)
                .HasConstraintName("FK_ShareRide_RideShareId_RideShare");

            entity.HasOne(d => d.SharedByUser).WithMany(p => p.ShareRides)
                .HasForeignKey(d => d.SharedByUserId)
                .HasConstraintName("FK_ShareRide_SharedByUserId_User");
        });

        modelBuilder.Entity<Stopover>(entity =>
        {
            entity.ToTable("Stopover");

            entity.Property(e => e.Latitude).HasColumnType("decimal(9, 6)");
            entity.Property(e => e.LocationName).HasMaxLength(200);
            entity.Property(e => e.Longitude).HasColumnType("decimal(9, 6)");
            entity.Property(e => e.RouteKm).HasColumnType("decimal(10, 3)");
            entity.Property(e => e.StopType)
                .HasMaxLength(20)
                .IsUnicode(false);

            entity.HasOne(d => d.RideShare).WithMany(p => p.Stopovers)
                .HasForeignKey(d => d.RideShareId)
                .HasConstraintName("FK_Stopover_RideShareId_RideShare");

            entity.HasOne(d => d.RideBooking).WithMany(p => p.Stopovers)
                .HasPrincipalKey(p => new { p.BookingId, p.RideShareId })
                .HasForeignKey(d => new { d.BookingId, d.RideShareId })
                .HasConstraintName("FK_Stopover_BookingId_RideShareId_RideBooking");
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("User");

            entity.HasIndex(e => e.NormalizedEmail, "UX_User_NormalizedEmail")
                .IsUnique()
                .HasFilter("([NormalizedEmail] IS NOT NULL)");

            entity.Property(e => e.CurrentMode)
                .HasMaxLength(10)
                .IsUnicode(false);
            entity.Property(e => e.Email).HasMaxLength(256);
            entity.Property(e => e.FullName).HasMaxLength(100);
            entity.Property(e => e.LockoutEnabled).HasDefaultValue(true);
            entity.Property(e => e.NormalizedEmail).HasMaxLength(256);
            entity.Property(e => e.NormalizedUserName).HasMaxLength(256);
            entity.Property(e => e.PasswordHash).HasMaxLength(512);
            entity.Property(e => e.PhoneNumber).HasMaxLength(30);
            entity.Property(e => e.ProfileImageUrl).HasMaxLength(500);
            entity.Property(e => e.UserName).HasMaxLength(256);

            entity.Property(x => x.Gender)
                  .HasMaxLength(20);

        });

        modelBuilder.Entity<UserPreference>(entity =>
        {
            entity.HasKey(e => new { e.UserId, e.PreferenceId });

            entity.ToTable("UserPreference");

            entity.HasOne(d => d.Preference).WithMany(p => p.UserPreferences)
                .HasForeignKey(d => d.PreferenceId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_UserPreference_PreferenceId_Preference");

            entity.HasOne(d => d.User).WithMany(p => p.UserPreferences)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_UserPreference_UserId_User");
        });

        modelBuilder.Entity<Vehicle>(entity =>
        {
            entity.ToTable("Vehicle");

            if(VehicleManagementEnabled) entity.HasAlternateKey(e=>new{e.VehicleId,e.UserId}).HasName("UQ_Vehicle_VehicleId_UserId");
            else entity.HasIndex(e => new { e.VehicleId, e.UserId }, "UQ_Vehicle_VehicleId_UserId").IsUnique();

            entity.Property(e => e.Color).HasMaxLength(30);
            entity.Property(e => e.Make).HasMaxLength(50);
            entity.Property(e => e.Model).HasMaxLength(50);
            entity.Property(e => e.RegistrationNumber).HasMaxLength(30);
            entity.Property(e => e.UserId).IsRequired();

            entity.HasOne(d => d.User).WithMany(p => p.Vehicles)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Vehicle_UserId_User");
        });

        modelBuilder.Entity<RideNavigationState>(entity =>
        {
            entity.ToTable("RideNavigationState", "dbo");
            entity.HasKey(e => e.RideShareId);
            entity.Property(e => e.RideShareId).ValueGeneratedNever();
            entity.Property(e => e.RideVersion).HasColumnType("binary(8)");
            entity.Property(e => e.Status).HasMaxLength(32).IsUnicode(false);
            entity.Property(e => e.StateVersion).IsRowVersion();
            entity.HasOne<RideShare>().WithOne()
                .HasForeignKey<RideNavigationState>(e => e.RideShareId)
                .OnDelete(DeleteBehavior.NoAction);
        });
        modelBuilder.Entity<GroupMessage>(entity =>
        {
            // GroupMessage ka RideGroup ke saath relation.
            entity.HasOne<RideGroup>()
                .WithMany()
                .HasForeignKey(e => e.GroupId)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("FK_GroupMessage_RideGroup");

            // Message bhejne wale User ke saath relation.
            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(e => e.SenderUserId)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("FK_GroupMessage_User");
            // Actual SQL Server table ka naam.
            entity.ToTable("GroupMessage", "dbo");

            // Primary key.
            entity.HasKey(e => e.GroupMessageId)
                .HasName("PK_GroupMessage");

            // Message ID database generate karega.
            entity.Property(e => e.GroupMessageId)
                .ValueGeneratedOnAdd();

            // Message ki maximum length.
            entity.Property(e => e.MessageText)
                .HasMaxLength(500)
                .IsRequired();

            // Database timestamp ka default value.
            entity.Property(e => e.SentAt)
                .HasColumnType("datetime2(7)")
                .HasDefaultValueSql("SYSUTCDATETIME()");

            // Group messages retrieve karne ka index.
            entity.HasIndex(e => new
            {
                e.GroupId,
                e.GroupMessageId
            })
            .HasDatabaseName("IX_GroupMessage_Group_Message");

            // Duplicate message save nahi hoga.
            entity.HasIndex(e => new
            {
                e.SenderUserId,
                e.ClientMessageId
            })
            .IsUnique()
            .HasDatabaseName("UX_GroupMessage_Sender_ClientId");
        });
        if (VehicleManagementEnabled)
        {
            modelBuilder.Entity<Vehicle>().Property(v=>v.VehicleType).HasMaxLength(10).IsUnicode(false);
            modelBuilder.Entity<Vehicle>().Property(v=>v.RowVersion).IsRowVersion();
            modelBuilder.Entity<DriverDocument>().Property(d=>d.VehicleId);
            modelBuilder.Entity<DriverDocument>().HasOne<Vehicle>().WithMany()
                .HasForeignKey(d=>new{d.VehicleId,d.UserId}).HasPrincipalKey(v=>new{v.VehicleId,v.UserId})
                .OnDelete(DeleteBehavior.NoAction);
        }
        else
        {
            var vehicle=modelBuilder.Entity<Vehicle>();
            vehicle.Ignore(v=>v.VehicleType);vehicle.Ignore(v=>v.IsActive);
            vehicle.Ignore(v=>v.DeactivatedAt);vehicle.Ignore(v=>v.DeletedAt);vehicle.Ignore(v=>v.RowVersion);
            modelBuilder.Entity<DriverDocument>().Ignore(d=>d.VehicleId);
        }
        if(JourneySharingEnabled)
        {
            modelBuilder.Entity<ShareRide>().Property(s=>s.BookingId);
            modelBuilder.Entity<ShareRide>().Property(s=>s.IncludeOwnLocation);
        }
        else
        {
            modelBuilder.Entity<ShareRide>().Ignore(s=>s.BookingId);
            modelBuilder.Entity<ShareRide>().Ignore(s=>s.IncludeOwnLocation);
        }
        ConfigureSavedPlaces(modelBuilder);
        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}

