-- Schema only from fyp_Humrah. Apply with sqlcmd -b in fyp_Humrah_Test only.
IF DB_NAME() <> N'fyp_Humrah_Test' THROW 50000, 'Incorrect schema target.', 1;
SET XACT_ABORT ON;
SET ANSI_NULLS ON; SET QUOTED_IDENTIFIER ON; SET ANSI_PADDING ON; SET ANSI_WARNINGS ON; SET CONCAT_NULL_YIELDS_NULL ON; SET ARITHABORT ON; SET NUMERIC_ROUNDABORT OFF;
BEGIN TRANSACTION;
CREATE TABLE [dbo].[BookingPickupEstimate] (
    [BookingId] int NOT NULL,
    [DriverDistanceToPickupKm] decimal(10,3) NULL,
    [DriverEtaToPickupMinutes] smallint NULL,
    [DriverEstimatedArrivalAt] datetime2(7) NULL,
    [RiderDistanceToPickupKm] decimal(10,3) NULL,
    [RiderEtaToPickupMinutes] smallint NULL,
    [EstimateMethod] varchar(20) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
    [DriverLocationCapturedAt] datetime2(7) NULL,
    [RiderLocationCapturedAt] datetime2(7) NULL,
    [CalculatedAt] datetime2(7) NULL
);
CREATE TABLE [dbo].[DriverDocument] (
    [DocumentId] int IDENTITY(1,1) NOT NULL,
    [UserId] int NULL,
    [DocumentType] varchar(30) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
    [DocumentNumber] nvarchar(100) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
    [DocumentPath] nvarchar(500) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
    [ExpiryDate] date NULL,
    [VerificationStatus] varchar(20) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
    [UploadedAt] datetime2(7) NULL
);
CREATE TABLE [dbo].[EmergencyContact] (
    [ContactId] int IDENTITY(1,1) NOT NULL,
    [UserId] int NULL,
    [ContactName] nvarchar(100) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
    [PhoneNumber] nvarchar(30) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
    [Relationship] nvarchar(50) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
    [IsPrimary] bit NULL,
    [IsActive] bit NULL
);
CREATE TABLE [dbo].[GroupInvitation] (
    [InvitationId] int IDENTITY(1,1) NOT NULL,
    [GroupId] int NULL,
    [SenderUserId] int NULL,
    [ReceiverUserId] int NULL,
    [InvitationStatus] varchar(20) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
    [SentAt] datetime2(7) NULL,
    [ExpiresAt] datetime2(7) NULL
);
CREATE TABLE [dbo].[GroupMembers] (
    [GroupMemberId] int IDENTITY(1,1) NOT NULL,
    [GroupId] int NULL,
    [UserId] int NULL,
    [MembershipStatus] varchar(20) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
    [JoinedAt] datetime2(7) NULL
);
CREATE TABLE [dbo].[GroupRoute] (
    [GroupRouteId] int IDENTITY(1,1) NOT NULL,
    [GroupId] int NULL,
    [RouteName] nvarchar(100) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
    [Origin] nvarchar(200) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
    [Destination] nvarchar(200) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
    [OriginLatitude] decimal(9,6) NULL,
    [OriginLongitude] decimal(9,6) NULL,
    [DestinationLatitude] decimal(9,6) NULL,
    [DestinationLongitude] decimal(9,6) NULL,
    [IsActive] bit NULL
);
CREATE TABLE [dbo].[GroupRouteStop] (
    [GroupRouteStopId] int IDENTITY(1,1) NOT NULL,
    [GroupRouteId] int NULL,
    [StopOrder] int NULL,
    [LocationName] nvarchar(200) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
    [Latitude] decimal(9,6) NULL,
    [Longitude] decimal(9,6) NULL
);
CREATE TABLE [dbo].[GroupSchedule] (
    [GroupScheduleId] int IDENTITY(1,1) NOT NULL,
    [GroupRouteId] int NULL,
    [GroupId] int NULL,
    [DaysOfWeekMask] tinyint NULL,
    [DepartureTime] time(7) NULL,
    [WindowStartTime] time(7) NULL,
    [WindowEndTime] time(7) NULL,
    [EffectiveFrom] date NULL,
    [EffectiveUntil] date NULL,
    [IsActive] bit NULL
);
CREATE TABLE [dbo].[IssueReport] (
    [ReportId] int IDENTITY(1,1) NOT NULL,
    [ReportedByUserId] int NULL,
    [RideShareId] int NULL,
    [BookingId] int NULL,
    [RideEventId] int NULL,
    [Title] nvarchar(150) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
    [Description] nvarchar(2000) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
    [ReportStatus] varchar(20) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
    [CreatedAt] datetime2(7) NULL,
    [ResolvedAt] datetime2(7) NULL
);
CREATE TABLE [dbo].[JourneyPreference] (
    [JourneyPreferenceId] int IDENTITY(1,1) NOT NULL,
    [PreferenceId] int NULL,
    [RiderTripPlanId] int NULL,
    [RideShareId] int NULL,
    [BooleanValue] bit NULL,
    [NumberValue] int NULL,
    [AllowCompromise] bit NOT NULL CONSTRAINT [DF_JourneyPreference_AllowCompromise] DEFAULT ((0))
);
CREATE TABLE [dbo].[Notification] (
    [NotificationId] int IDENTITY(1,1) NOT NULL,
    [UserId] int NULL,
    [Title] nvarchar(150) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
    [Message] nvarchar(1000) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
    [NotificationType] varchar(50) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
    [RideShareId] int NULL,
    [BookingId] int NULL,
    [RideEventId] int NULL,
    [DedupKey] nvarchar(160) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
    [IsRead] bit NULL,
    [DeliveryStatus] varchar(20) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
    [AttemptCount] int NULL,
    [LastAttemptAt] datetime2(7) NULL,
    [NextAttemptAt] datetime2(7) NULL,
    [AcknowledgedAt] datetime2(7) NULL,
    [CreatedAt] datetime2(7) NULL
);
CREATE TABLE [dbo].[Preference] (
    [PreferenceId] int IDENTITY(1,1) NOT NULL,
    [PreferenceCode] varchar(60) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
    [PreferenceName] nvarchar(100) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
    [ValueType] varchar(10) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
    [CreatedByUserId] int NULL
);
CREATE TABLE [dbo].[Rating] (
    [RatingId] int IDENTITY(1,1) NOT NULL,
    [BookingId] int NULL,
    [ReviewerUserId] int NULL,
    [ReviewedUserId] int NULL,
    [Score] int NULL,
    [ReviewText] nvarchar(1000) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
    [CreatedAt] datetime2(7) NULL,
    [FeedbackTagsJson] nvarchar(400) COLLATE SQL_Latin1_General_CP1_CI_AS NULL
);
CREATE TABLE [dbo].[RideBooking] (
    [BookingId] int IDENTITY(1,1) NOT NULL,
    [RequestId] int NULL,
    [RideShareId] int NULL,
    [RiderUserId] int NULL,
    [BookingStatus] varchar(20) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
    [ConfirmedAt] datetime2(7) NULL,
    [ScheduledPickupAt] datetime2(7) NULL,
    [PickupTime] datetime2(7) NULL,
    [DropoffTime] datetime2(7) NULL
);
CREATE TABLE [dbo].[RideCostCalculation] (
    [CostCalculationId] int IDENTITY(1,1) NOT NULL,
    [RequestId] int NULL,
    [CalculationStatus] varchar(20) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
    [JourneyCostSnapshot] decimal(12,2) NULL,
    [EstimatedAmount] decimal(12,2) NULL,
    [LockedAmount] decimal(12,2) NULL,
    [MaximumAcceptedAmount] decimal(12,2) NULL,
    [CurrentAmount] decimal(12,2) NULL,
    [FinalAmount] decimal(12,2) NULL,
    [SharedDistanceKm] decimal(10,3) NULL,
    [EligibleDetourAmount] decimal(12,2) NULL,
    [PlatformFeeAmount] decimal(12,2) NULL,
    [CapAdjustmentAmount] decimal(12,2) NULL,
    [SegmentBreakdownJson] nvarchar(max) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
    [LastCalculatedAt] datetime2(7) NULL,
    [FinalizedAt] datetime2(7) NULL,
    [RowVersion] rowversion NOT NULL
);
CREATE TABLE [dbo].[RideEvent] (
    [EventId] int IDENTITY(1,1) NOT NULL,
    [RideShareId] int NULL,
    [BookingId] int NULL,
    [UserId] int NULL,
    [EventType] varchar(50) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
    [EventDataJson] nvarchar(max) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
    [OccurredAt] datetime2(7) NULL
);
CREATE TABLE [dbo].[RideGroup] (
    [GroupId] int IDENTITY(1,1) NOT NULL,
    [CreatedByUserId] int NULL,
    [GroupName] nvarchar(100) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
    [Description] nvarchar(500) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
    [IsActive] bit NULL,
    [CreatedAt] datetime2(7) NULL
);
CREATE TABLE [dbo].[RideLiveStatus] (
    [LiveStatusId] int IDENTITY(1,1) NOT NULL,
    [RideShareId] int NULL,
    [UserId] int NULL,
    [BookingId] int NULL,
    [ParticipantRole] varchar(10) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
    [TravelStatus] varchar(30) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
    [Latitude] decimal(9,6) NULL,
    [Longitude] decimal(9,6) NULL,
    [LocationAccuracyMeters] decimal(8,2) NULL,
    [HeadingDegrees] smallint NULL,
    [SpeedKmh] decimal(6,2) NULL,
    [RouteProgressKm] decimal(10,3) NULL,
    [ExpectedReadyAt] datetime2(7) NULL,
    [LocationSharingEnabled] bit NULL,
    [LocationCapturedAt] datetime2(7) NULL,
    [LocationReceivedAt] datetime2(7) NULL,
    [StatusChangedAt] datetime2(7) NULL,
    [LastUpdatedAt] datetime2(7) NULL,
    [TrackingEndedAt] datetime2(7) NULL
);
CREATE TABLE [dbo].[RideMessage] (
    [MessageId] int IDENTITY(1,1) NOT NULL,
    [BookingId] int NULL,
    [RideShareId] int NULL,
    [SenderUserId] int NULL,
    [RecipientUserId] int NULL,
    [MessageText] nvarchar(2000) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
    [SentAt] datetime2(7) NULL,
    [ReadAt] datetime2(7) NULL
);
CREATE TABLE [dbo].[RideNavigationState] (
    [RideShareId] int NOT NULL,
    [RouteId] uniqueidentifier NULL,
    [RideVersion] binary(8) NULL,
    [RouteJson] nvarchar(max) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
    [Status] varchar(32) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
    [GeometryProgressMeters] float(53) NOT NULL CONSTRAINT [DF__RideNavig__Geome__214BF109] DEFAULT ((0)),
    [GeometryLengthMeters] float(53) NOT NULL CONSTRAINT [DF__RideNavig__Geome__22401542] DEFAULT ((0)),
    [DistanceFromRouteMeters] float(53) NULL,
    [ConsecutiveOffRoute] int NOT NULL CONSTRAINT [DF__RideNavig__Conse__2334397B] DEFAULT ((0)),
    [LastProcessedCapturedAt] datetime2(7) NULL,
    [LastOnRouteCapturedAt] datetime2(7) NULL,
    [LastOffRouteCapturedAt] datetime2(7) NULL,
    [LastAttemptAt] datetime2(7) NULL,
    [CalculatedAt] datetime2(7) NULL,
    [StateVersion] rowversion NOT NULL
);
CREATE TABLE [dbo].[RideRequest] (
    [RequestId] int IDENTITY(1,1) NOT NULL,
    [RideShareId] int NULL,
    [RiderUserId] int NULL,
    [InitiatedByUserId] int NULL,
    [TripPlanId] int NULL,
    [PickupLocation] nvarchar(200) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
    [DropoffLocation] nvarchar(200) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
    [PickupLatitude] decimal(9,6) NULL,
    [PickupLongitude] decimal(9,6) NULL,
    [DropoffLatitude] decimal(9,6) NULL,
    [DropoffLongitude] decimal(9,6) NULL,
    [PickupRouteKm] decimal(10,3) NULL,
    [DropoffRouteKm] decimal(10,3) NULL,
    [RequestedSeats] int NULL,
    [LuggageBags] smallint NULL,
    [PreferenceAgreementJson] nvarchar(max) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
    [RequestStatus] varchar(20) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
    [RequestedAt] datetime2(7) NULL
);
CREATE TABLE [dbo].[RiderTripPlan] (
    [TripPlanId] int IDENTITY(1,1) NOT NULL,
    [UserId] int NULL,
    [Origin] nvarchar(200) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
    [Destination] nvarchar(200) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
    [OriginLatitude] decimal(9,6) NULL,
    [OriginLongitude] decimal(9,6) NULL,
    [DestinationLatitude] decimal(9,6) NULL,
    [DestinationLongitude] decimal(9,6) NULL,
    [DepartureWindowStart] datetime2(7) NULL,
    [DepartureWindowEnd] datetime2(7) NULL,
    [ExpiresAt] datetime2(7) NULL,
    [RequiredSeats] int NULL,
    [LuggageBags] smallint NULL,
    [PlanStatus] varchar(20) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
    [CreatedAt] datetime2(7) NULL,
    [TripMode] varchar(10) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL CONSTRAINT [DF_RiderTripPlan_TripMode] DEFAULT ('Scheduled')
);
CREATE TABLE [dbo].[RideSeat] (
    [RideSeatId] int IDENTITY(1,1) NOT NULL,
    [RideShareId] int NULL,
    [SeatNumber] int NULL,
    [BookingId] int NULL
);
CREATE TABLE [dbo].[RideShare] (
    [RideShareId] int IDENTITY(1,1) NOT NULL,
    [DriverUserId] int NULL,
    [VehicleId] int NULL,
    [GroupId] int NULL,
    [GroupScheduleId] int NULL,
    [Visibility] varchar(20) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
    [Origin] nvarchar(200) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
    [Destination] nvarchar(200) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
    [OriginLatitude] decimal(9,6) NULL,
    [OriginLongitude] decimal(9,6) NULL,
    [DestinationLatitude] decimal(9,6) NULL,
    [DestinationLongitude] decimal(9,6) NULL,
    [RouteDistanceKm] decimal(10,3) NULL,
    [RouteGeometryJson] nvarchar(max) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
    [DepartureTime] datetime2(7) NULL,
    [JourneyCost] decimal(12,2) NULL,
    [RideStatus] varchar(20) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
    [RowVersion] rowversion NOT NULL,
    [LuggageCapacity] smallint NULL,
    [DetourToleranceKm] decimal(6,2) NULL,
    [CreatedAt] datetime2(7) NULL,
    [RideMode] varchar(10) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL CONSTRAINT [DF_RideShare_RideMode] DEFAULT ('Scheduled')
);
CREATE TABLE [dbo].[ShareRide] (
    [ShareRideId] int IDENTITY(1,1) NOT NULL,
    [RideShareId] int NULL,
    [SharedByUserId] int NULL,
    [ShareTokenHash] binary(32) NULL,
    [ExpiresAt] datetime2(7) NULL,
    [RevokedAt] datetime2(7) NULL,
    [CreatedAt] datetime2(7) NULL
);
CREATE TABLE [dbo].[Stopover] (
    [StopoverId] int IDENTITY(1,1) NOT NULL,
    [RideShareId] int NULL,
    [BookingId] int NULL,
    [LocationName] nvarchar(200) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
    [Latitude] decimal(9,6) NULL,
    [Longitude] decimal(9,6) NULL,
    [StopOrder] int NULL,
    [RouteKm] decimal(10,3) NULL,
    [StopType] varchar(20) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
    [EstimatedArrivalTime] datetime2(7) NULL
);
CREATE TABLE [dbo].[User] (
    [UserId] int IDENTITY(1,1) NOT NULL,
    [FullName] nvarchar(100) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
    [UserName] nvarchar(256) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
    [Email] nvarchar(256) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
    [PasswordHash] nvarchar(512) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
    [PhoneNumber] nvarchar(30) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
    [ProfileImageUrl] nvarchar(500) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
    [CurrentMode] varchar(10) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
    [DriverVerified] bit NULL,
    [CreatedAt] datetime2(7) NULL,
    [NormalizedEmail] nvarchar(256) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
    [NormalizedUserName] nvarchar(256) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
    [EmailConfirmed] bit NOT NULL CONSTRAINT [DF__User__EmailConfi__4E53A1AA] DEFAULT ((0)),
    [PhoneNumberConfirmed] bit NOT NULL CONSTRAINT [DF__User__PhoneNumbe__4F47C5E3] DEFAULT ((0)),
    [SecurityStamp] nvarchar(max) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
    [ConcurrencyStamp] nvarchar(max) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
    [LockoutEnabled] bit NOT NULL CONSTRAINT [DF__User__LockoutEna__503BEA1C] DEFAULT ((1)),
    [LockoutEnd] datetimeoffset(7) NULL,
    [AccessFailedCount] int NOT NULL CONSTRAINT [DF__User__AccessFail__51300E55] DEFAULT ((0)),
    [Gender] nvarchar(20) COLLATE SQL_Latin1_General_CP1_CI_AS NULL
);
CREATE TABLE [dbo].[UserPreference] (
    [UserId] int NOT NULL,
    [PreferenceId] int NOT NULL,
    [BooleanValue] bit NULL,
    [NumberValue] int NULL,
    [AllowCompromise] bit NOT NULL CONSTRAINT [DF_UserPreference_AllowCompromise] DEFAULT ((0))
);
CREATE TABLE [dbo].[Vehicle] (
    [VehicleId] int IDENTITY(1,1) NOT NULL,
    [UserId] int NULL,
    [Make] nvarchar(50) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
    [Model] nvarchar(50) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
    [ModelYear] smallint NULL,
    [Color] nvarchar(30) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
    [RegistrationNumber] nvarchar(30) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
    [PassengerCapacity] int NULL,
    [IsVerified] bit NULL,
    [RegistrationAuthority] nvarchar(40) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
    [NormalizedRegistrationNumber] AS (CONVERT([nvarchar](30),upper(replace(replace(ltrim(rtrim([RegistrationNumber])),'-',''),' ','')))) PERSISTED
);
ALTER TABLE [dbo].[RideNavigationState] ADD CONSTRAINT [PK__RideNavi__65B352F42209017F] PRIMARY KEY CLUSTERED ([RideShareId] ASC);
ALTER TABLE [dbo].[User] ADD CONSTRAINT [PK_User] PRIMARY KEY CLUSTERED ([UserId] ASC);
CREATE UNIQUE NONCLUSTERED INDEX [UX_User_NormalizedEmail] ON [dbo].[User] ([NormalizedEmail] ASC) WHERE ([NormalizedEmail] IS NOT NULL);
CREATE UNIQUE NONCLUSTERED INDEX [UX_User_PhoneNumber] ON [dbo].[User] ([PhoneNumber] ASC) WHERE ([PhoneNumber] IS NOT NULL);
ALTER TABLE [dbo].[Vehicle] ADD CONSTRAINT [PK_Vehicle] PRIMARY KEY CLUSTERED ([VehicleId] ASC);
ALTER TABLE [dbo].[Vehicle] ADD CONSTRAINT [UQ_Vehicle_VehicleId_UserId] UNIQUE NONCLUSTERED ([VehicleId] ASC, [UserId] ASC);
CREATE NONCLUSTERED INDEX [IX_Vehicle_UserId] ON [dbo].[Vehicle] ([UserId] ASC);
CREATE UNIQUE NONCLUSTERED INDEX [UX_Vehicle_Authority_Registration] ON [dbo].[Vehicle] ([RegistrationAuthority] ASC, [NormalizedRegistrationNumber] ASC) WHERE ([RegistrationAuthority] IS NOT NULL AND [RegistrationNumber] IS NOT NULL);
ALTER TABLE [dbo].[DriverDocument] ADD CONSTRAINT [PK_DriverDocument] PRIMARY KEY CLUSTERED ([DocumentId] ASC);
CREATE NONCLUSTERED INDEX [IX_DriverDocument_UserId_Status] ON [dbo].[DriverDocument] ([UserId] ASC, [VerificationStatus] ASC);
CREATE UNIQUE NONCLUSTERED INDEX [UX_DriverDocument_User_Type_Pending] ON [dbo].[DriverDocument] ([UserId] ASC, [DocumentType] ASC) WHERE ([VerificationStatus]='Pending' AND [UserId] IS NOT NULL AND [DocumentType] IS NOT NULL);
ALTER TABLE [dbo].[EmergencyContact] ADD CONSTRAINT [PK_EmergencyContact] PRIMARY KEY CLUSTERED ([ContactId] ASC);
ALTER TABLE [dbo].[RideGroup] ADD CONSTRAINT [PK_RideGroup] PRIMARY KEY CLUSTERED ([GroupId] ASC);
ALTER TABLE [dbo].[GroupMembers] ADD CONSTRAINT [PK_GroupMembers] PRIMARY KEY CLUSTERED ([GroupMemberId] ASC);
ALTER TABLE [dbo].[GroupInvitation] ADD CONSTRAINT [PK_GroupInvitation] PRIMARY KEY CLUSTERED ([InvitationId] ASC);
ALTER TABLE [dbo].[RideShare] ADD CONSTRAINT [PK_RideShare] PRIMARY KEY CLUSTERED ([RideShareId] ASC);
ALTER TABLE [dbo].[RiderTripPlan] ADD CONSTRAINT [PK_RiderTripPlan] PRIMARY KEY CLUSTERED ([TripPlanId] ASC);
ALTER TABLE [dbo].[RiderTripPlan] ADD CONSTRAINT [UQ_RiderTripPlan_TripPlanId_UserId] UNIQUE NONCLUSTERED ([TripPlanId] ASC, [UserId] ASC);
ALTER TABLE [dbo].[Preference] ADD CONSTRAINT [PK_Preference] PRIMARY KEY CLUSTERED ([PreferenceId] ASC);
ALTER TABLE [dbo].[UserPreference] ADD CONSTRAINT [PK_UserPreference] PRIMARY KEY CLUSTERED ([UserId] ASC, [PreferenceId] ASC);
ALTER TABLE [dbo].[JourneyPreference] ADD CONSTRAINT [PK_JourneyPreference] PRIMARY KEY CLUSTERED ([JourneyPreferenceId] ASC);
ALTER TABLE [dbo].[RideRequest] ADD CONSTRAINT [PK_RideRequest] PRIMARY KEY CLUSTERED ([RequestId] ASC);
ALTER TABLE [dbo].[RideRequest] ADD CONSTRAINT [UQ_RideRequest_RequestId_RideShareId_RiderUserId] UNIQUE NONCLUSTERED ([RequestId] ASC, [RideShareId] ASC, [RiderUserId] ASC);
ALTER TABLE [dbo].[RideBooking] ADD CONSTRAINT [PK_RideBooking] PRIMARY KEY CLUSTERED ([BookingId] ASC);
ALTER TABLE [dbo].[RideBooking] ADD CONSTRAINT [UQ_RideBooking_BookingId_RideShareId] UNIQUE NONCLUSTERED ([BookingId] ASC, [RideShareId] ASC);
ALTER TABLE [dbo].[RideBooking] ADD CONSTRAINT [UQ_RideBooking_BookingId_RideShareId_RiderUserId] UNIQUE NONCLUSTERED ([BookingId] ASC, [RideShareId] ASC, [RiderUserId] ASC);
ALTER TABLE [dbo].[RideSeat] ADD CONSTRAINT [PK_RideSeat] PRIMARY KEY CLUSTERED ([RideSeatId] ASC);
ALTER TABLE [dbo].[Stopover] ADD CONSTRAINT [PK_Stopover] PRIMARY KEY CLUSTERED ([StopoverId] ASC);
ALTER TABLE [dbo].[Rating] ADD CONSTRAINT [PK_Rating] PRIMARY KEY CLUSTERED ([RatingId] ASC);
CREATE UNIQUE NONCLUSTERED INDEX [UX_Rating_Booking_Reviewer] ON [dbo].[Rating] ([BookingId] ASC, [ReviewerUserId] ASC);
ALTER TABLE [dbo].[RideEvent] ADD CONSTRAINT [PK_RideEvent] PRIMARY KEY CLUSTERED ([EventId] ASC);
ALTER TABLE [dbo].[RideEvent] ADD CONSTRAINT [UQ_RideEvent_EventId_RideShareId] UNIQUE NONCLUSTERED ([EventId] ASC, [RideShareId] ASC);
ALTER TABLE [dbo].[IssueReport] ADD CONSTRAINT [PK_IssueReport] PRIMARY KEY CLUSTERED ([ReportId] ASC);
ALTER TABLE [dbo].[Notification] ADD CONSTRAINT [PK_Notification] PRIMARY KEY CLUSTERED ([NotificationId] ASC);
CREATE UNIQUE NONCLUSTERED INDEX [UX_Notification_User_Dedup] ON [dbo].[Notification] ([UserId] ASC, [DedupKey] ASC) WHERE ([DedupKey] IS NOT NULL);
CREATE NONCLUSTERED INDEX [IX_Notification_DeliveryDue] ON [dbo].[Notification] ([DeliveryStatus] ASC, [NextAttemptAt] ASC, [NotificationId] ASC) INCLUDE ([UserId], [AttemptCount], [AcknowledgedAt]);
CREATE NONCLUSTERED INDEX [IX_Notification_User_Inbox] ON [dbo].[Notification] ([UserId] ASC, [NotificationId] DESC) INCLUDE ([IsRead]);
ALTER TABLE [dbo].[ShareRide] ADD CONSTRAINT [PK_ShareRide] PRIMARY KEY CLUSTERED ([ShareRideId] ASC);
ALTER TABLE [dbo].[GroupRoute] ADD CONSTRAINT [PK_GroupRoute] PRIMARY KEY CLUSTERED ([GroupRouteId] ASC);
ALTER TABLE [dbo].[GroupRoute] ADD CONSTRAINT [UQ_GroupRoute_GroupRouteId_GroupId] UNIQUE NONCLUSTERED ([GroupRouteId] ASC, [GroupId] ASC);
ALTER TABLE [dbo].[GroupRouteStop] ADD CONSTRAINT [PK_GroupRouteStop] PRIMARY KEY CLUSTERED ([GroupRouteStopId] ASC);
ALTER TABLE [dbo].[GroupSchedule] ADD CONSTRAINT [PK_GroupSchedule] PRIMARY KEY CLUSTERED ([GroupScheduleId] ASC);
ALTER TABLE [dbo].[GroupSchedule] ADD CONSTRAINT [UQ_GroupSchedule_GroupScheduleId_GroupId] UNIQUE NONCLUSTERED ([GroupScheduleId] ASC, [GroupId] ASC);
ALTER TABLE [dbo].[RideLiveStatus] ADD CONSTRAINT [PK_RideLiveStatus] PRIMARY KEY CLUSTERED ([LiveStatusId] ASC);
ALTER TABLE [dbo].[BookingPickupEstimate] ADD CONSTRAINT [PK_BookingPickupEstimate] PRIMARY KEY CLUSTERED ([BookingId] ASC);
ALTER TABLE [dbo].[RideCostCalculation] ADD CONSTRAINT [PK_RideCostCalculation] PRIMARY KEY CLUSTERED ([CostCalculationId] ASC);
ALTER TABLE [dbo].[RideMessage] ADD CONSTRAINT [PK_RideMessage] PRIMARY KEY CLUSTERED ([MessageId] ASC);
CREATE NONCLUSTERED INDEX [IX_RideMessage_Booking_Message] ON [dbo].[RideMessage] ([BookingId] ASC, [MessageId] ASC) INCLUDE ([RideShareId], [SenderUserId], [RecipientUserId], [ReadAt]);
CREATE NONCLUSTERED INDEX [IX_RideMessage_Recipient_Booking_Unread] ON [dbo].[RideMessage] ([RecipientUserId] ASC, [BookingId] ASC, [MessageId] ASC) INCLUDE ([RideShareId], [SenderUserId], [ReadAt]) WHERE ([ReadAt] IS NULL);
ALTER TABLE [dbo].[DriverDocument] WITH CHECK ADD CONSTRAINT [CK_DriverDocument_DocumentType] CHECK ([DocumentType]='VEHICLE_SIDE' OR [DocumentType]='VEHICLE_REAR' OR [DocumentType]='VEHICLE_FRONT' OR [DocumentType]='VEHICLE_REGISTRATION' OR [DocumentType]='LICENSE' OR [DocumentType]='IDENTITY_PHOTO' OR [DocumentType]='CNIC_BACK' OR [DocumentType]='CNIC_FRONT');
ALTER TABLE [dbo].[DriverDocument] WITH CHECK ADD CONSTRAINT [CK_DriverDocument_VerificationStatus] CHECK ([VerificationStatus]='Rejected' OR [VerificationStatus]='Approved' OR [VerificationStatus]='Pending');
ALTER TABLE [dbo].[Rating] WITH CHECK ADD CONSTRAINT [CK_Rating_ValidSubmission] CHECK ([BookingId] IS NOT NULL AND [ReviewerUserId] IS NOT NULL AND [ReviewedUserId] IS NOT NULL AND ([Score]>=(1) AND [Score]<=(5)) AND [ReviewerUserId]<>[ReviewedUserId]);
ALTER TABLE [dbo].[RiderTripPlan] WITH CHECK ADD CONSTRAINT [CK_RiderTripPlan_TripMode] CHECK ([TripMode]='Scheduled' OR [TripMode]='Instant');
ALTER TABLE [dbo].[RideShare] WITH CHECK ADD CONSTRAINT [CK_RideShare_RideMode] CHECK ([RideMode]='Scheduled' OR [RideMode]='Instant');
ALTER TABLE [dbo].[User] WITH CHECK ADD CONSTRAINT [CK_User_EmailOrPhone] CHECK (nullif(ltrim(rtrim([Email])),N'') IS NOT NULL OR nullif(ltrim(rtrim([PhoneNumber])),N'') IS NOT NULL);
ALTER TABLE [dbo].[Vehicle] WITH CHECK ADD CONSTRAINT [CK_Vehicle_ModelYear] CHECK ([ModelYear]>=(1980) AND [ModelYear]<=(2100));
ALTER TABLE [dbo].[Vehicle] WITH CHECK ADD CONSTRAINT [CK_Vehicle_PassengerCapacity] CHECK ([PassengerCapacity]>(0));
ALTER TABLE [dbo].[Vehicle] WITH CHECK ADD CONSTRAINT [FK_Vehicle_UserId_User] FOREIGN KEY ([UserId]) REFERENCES [dbo].[User] ([UserId]);
ALTER TABLE [dbo].[DriverDocument] WITH CHECK ADD CONSTRAINT [FK_DriverDocument_UserId_User] FOREIGN KEY ([UserId]) REFERENCES [dbo].[User] ([UserId]);
ALTER TABLE [dbo].[EmergencyContact] WITH CHECK ADD CONSTRAINT [FK_EmergencyContact_UserId_User] FOREIGN KEY ([UserId]) REFERENCES [dbo].[User] ([UserId]);
ALTER TABLE [dbo].[RideGroup] WITH CHECK ADD CONSTRAINT [FK_RideGroup_CreatedByUserId_User] FOREIGN KEY ([CreatedByUserId]) REFERENCES [dbo].[User] ([UserId]);
ALTER TABLE [dbo].[GroupMembers] WITH CHECK ADD CONSTRAINT [FK_GroupMembers_UserId_User] FOREIGN KEY ([UserId]) REFERENCES [dbo].[User] ([UserId]);
ALTER TABLE [dbo].[GroupInvitation] WITH CHECK ADD CONSTRAINT [FK_GroupInvitation_SenderUserId_User] FOREIGN KEY ([SenderUserId]) REFERENCES [dbo].[User] ([UserId]);
ALTER TABLE [dbo].[GroupInvitation] WITH CHECK ADD CONSTRAINT [FK_GroupInvitation_ReceiverUserId_User] FOREIGN KEY ([ReceiverUserId]) REFERENCES [dbo].[User] ([UserId]);
ALTER TABLE [dbo].[RideShare] WITH CHECK ADD CONSTRAINT [FK_RideShare_DriverUserId_User] FOREIGN KEY ([DriverUserId]) REFERENCES [dbo].[User] ([UserId]);
ALTER TABLE [dbo].[RiderTripPlan] WITH CHECK ADD CONSTRAINT [FK_RiderTripPlan_UserId_User] FOREIGN KEY ([UserId]) REFERENCES [dbo].[User] ([UserId]);
ALTER TABLE [dbo].[RideRequest] WITH CHECK ADD CONSTRAINT [FK_RideRequest_RiderUserId_User] FOREIGN KEY ([RiderUserId]) REFERENCES [dbo].[User] ([UserId]);
ALTER TABLE [dbo].[Rating] WITH CHECK ADD CONSTRAINT [FK_Rating_ReviewerUserId_User] FOREIGN KEY ([ReviewerUserId]) REFERENCES [dbo].[User] ([UserId]);
ALTER TABLE [dbo].[Rating] WITH CHECK ADD CONSTRAINT [FK_Rating_ReviewedUserId_User] FOREIGN KEY ([ReviewedUserId]) REFERENCES [dbo].[User] ([UserId]);
ALTER TABLE [dbo].[RideEvent] WITH CHECK ADD CONSTRAINT [FK_RideEvent_UserId_User] FOREIGN KEY ([UserId]) REFERENCES [dbo].[User] ([UserId]);
ALTER TABLE [dbo].[RideNavigationState] WITH CHECK ADD CONSTRAINT [FK_RideNavigationState_RideShare] FOREIGN KEY ([RideShareId]) REFERENCES [dbo].[RideShare] ([RideShareId]);
ALTER TABLE [dbo].[IssueReport] WITH CHECK ADD CONSTRAINT [FK_IssueReport_ReportedByUserId_User] FOREIGN KEY ([ReportedByUserId]) REFERENCES [dbo].[User] ([UserId]);
ALTER TABLE [dbo].[Notification] WITH CHECK ADD CONSTRAINT [FK_Notification_UserId_User] FOREIGN KEY ([UserId]) REFERENCES [dbo].[User] ([UserId]);
ALTER TABLE [dbo].[ShareRide] WITH CHECK ADD CONSTRAINT [FK_ShareRide_SharedByUserId_User] FOREIGN KEY ([SharedByUserId]) REFERENCES [dbo].[User] ([UserId]);
ALTER TABLE [dbo].[RideLiveStatus] WITH CHECK ADD CONSTRAINT [FK_RideLiveStatus_UserId_User] FOREIGN KEY ([UserId]) REFERENCES [dbo].[User] ([UserId]);
ALTER TABLE [dbo].[RideMessage] WITH CHECK ADD CONSTRAINT [FK_RideMessage_SenderUserId_User] FOREIGN KEY ([SenderUserId]) REFERENCES [dbo].[User] ([UserId]);
ALTER TABLE [dbo].[RideMessage] WITH CHECK ADD CONSTRAINT [FK_RideMessage_RecipientUserId_User] FOREIGN KEY ([RecipientUserId]) REFERENCES [dbo].[User] ([UserId]);
ALTER TABLE [dbo].[GroupMembers] WITH CHECK ADD CONSTRAINT [FK_GroupMembers_GroupId_RideGroup] FOREIGN KEY ([GroupId]) REFERENCES [dbo].[RideGroup] ([GroupId]);
ALTER TABLE [dbo].[GroupInvitation] WITH CHECK ADD CONSTRAINT [FK_GroupInvitation_GroupId_RideGroup] FOREIGN KEY ([GroupId]) REFERENCES [dbo].[RideGroup] ([GroupId]);
ALTER TABLE [dbo].[GroupRoute] WITH CHECK ADD CONSTRAINT [FK_GroupRoute_GroupId_RideGroup] FOREIGN KEY ([GroupId]) REFERENCES [dbo].[RideGroup] ([GroupId]);
ALTER TABLE [dbo].[GroupRouteStop] WITH CHECK ADD CONSTRAINT [FK_GroupRouteStop_GroupRouteId_GroupRoute] FOREIGN KEY ([GroupRouteId]) REFERENCES [dbo].[GroupRoute] ([GroupRouteId]);
ALTER TABLE [dbo].[GroupSchedule] WITH CHECK ADD CONSTRAINT [FK_GroupSchedule_GroupRouteId_GroupId_GroupRoute] FOREIGN KEY ([GroupRouteId], [GroupId]) REFERENCES [dbo].[GroupRoute] ([GroupRouteId], [GroupId]);
ALTER TABLE [dbo].[RideShare] WITH CHECK ADD CONSTRAINT [FK_RideShare_GroupId_RideGroup] FOREIGN KEY ([GroupId]) REFERENCES [dbo].[RideGroup] ([GroupId]);
ALTER TABLE [dbo].[RideShare] WITH CHECK ADD CONSTRAINT [FK_RideShare_GroupScheduleId_GroupId_GroupSchedule] FOREIGN KEY ([GroupScheduleId], [GroupId]) REFERENCES [dbo].[GroupSchedule] ([GroupScheduleId], [GroupId]);
ALTER TABLE [dbo].[RideShare] WITH CHECK ADD CONSTRAINT [FK_RideShare_VehicleId_DriverUserId_Vehicle] FOREIGN KEY ([VehicleId], [DriverUserId]) REFERENCES [dbo].[Vehicle] ([VehicleId], [UserId]);
ALTER TABLE [dbo].[RideRequest] WITH CHECK ADD CONSTRAINT [FK_RideRequest_RideShareId_RideShare] FOREIGN KEY ([RideShareId]) REFERENCES [dbo].[RideShare] ([RideShareId]);
ALTER TABLE [dbo].[RideRequest] WITH CHECK ADD CONSTRAINT [FK_RideRequest_TripPlanId_RiderUserId_RiderTripPlan] FOREIGN KEY ([TripPlanId], [RiderUserId]) REFERENCES [dbo].[RiderTripPlan] ([TripPlanId], [UserId]);
ALTER TABLE [dbo].[RideBooking] WITH CHECK ADD CONSTRAINT [FK_RideBooking_RequestId_RideShareId_RiderUserId_RideRequest] FOREIGN KEY ([RequestId], [RideShareId], [RiderUserId]) REFERENCES [dbo].[RideRequest] ([RequestId], [RideShareId], [RiderUserId]);
ALTER TABLE [dbo].[RideSeat] WITH CHECK ADD CONSTRAINT [FK_RideSeat_RideShareId_RideShare] FOREIGN KEY ([RideShareId]) REFERENCES [dbo].[RideShare] ([RideShareId]);
ALTER TABLE [dbo].[RideSeat] WITH CHECK ADD CONSTRAINT [FK_RideSeat_BookingId_RideShareId_RideBooking] FOREIGN KEY ([BookingId], [RideShareId]) REFERENCES [dbo].[RideBooking] ([BookingId], [RideShareId]);
ALTER TABLE [dbo].[Stopover] WITH CHECK ADD CONSTRAINT [FK_Stopover_RideShareId_RideShare] FOREIGN KEY ([RideShareId]) REFERENCES [dbo].[RideShare] ([RideShareId]);
ALTER TABLE [dbo].[Stopover] WITH CHECK ADD CONSTRAINT [FK_Stopover_BookingId_RideShareId_RideBooking] FOREIGN KEY ([BookingId], [RideShareId]) REFERENCES [dbo].[RideBooking] ([BookingId], [RideShareId]);
ALTER TABLE [dbo].[Rating] WITH CHECK ADD CONSTRAINT [FK_Rating_BookingId_RideBooking] FOREIGN KEY ([BookingId]) REFERENCES [dbo].[RideBooking] ([BookingId]);
ALTER TABLE [dbo].[RideEvent] WITH CHECK ADD CONSTRAINT [FK_RideEvent_RideShareId_RideShare] FOREIGN KEY ([RideShareId]) REFERENCES [dbo].[RideShare] ([RideShareId]);
ALTER TABLE [dbo].[RideEvent] WITH CHECK ADD CONSTRAINT [FK_RideEvent_BookingId_RideShareId_RideBooking] FOREIGN KEY ([BookingId], [RideShareId]) REFERENCES [dbo].[RideBooking] ([BookingId], [RideShareId]);
ALTER TABLE [dbo].[IssueReport] WITH CHECK ADD CONSTRAINT [FK_IssueReport_RideShareId_RideShare] FOREIGN KEY ([RideShareId]) REFERENCES [dbo].[RideShare] ([RideShareId]);
ALTER TABLE [dbo].[IssueReport] WITH CHECK ADD CONSTRAINT [FK_IssueReport_BookingId_RideShareId_RideBooking] FOREIGN KEY ([BookingId], [RideShareId]) REFERENCES [dbo].[RideBooking] ([BookingId], [RideShareId]);
ALTER TABLE [dbo].[IssueReport] WITH CHECK ADD CONSTRAINT [FK_IssueReport_RideEventId_RideShareId_RideEvent] FOREIGN KEY ([RideEventId], [RideShareId]) REFERENCES [dbo].[RideEvent] ([EventId], [RideShareId]);
ALTER TABLE [dbo].[Notification] WITH CHECK ADD CONSTRAINT [FK_Notification_RideShareId_RideShare] FOREIGN KEY ([RideShareId]) REFERENCES [dbo].[RideShare] ([RideShareId]);
ALTER TABLE [dbo].[Notification] WITH CHECK ADD CONSTRAINT [FK_Notification_BookingId_RideShareId_RideBooking] FOREIGN KEY ([BookingId], [RideShareId]) REFERENCES [dbo].[RideBooking] ([BookingId], [RideShareId]);
ALTER TABLE [dbo].[Notification] WITH CHECK ADD CONSTRAINT [FK_Notification_RideEventId_RideShareId_RideEvent] FOREIGN KEY ([RideEventId], [RideShareId]) REFERENCES [dbo].[RideEvent] ([EventId], [RideShareId]);
ALTER TABLE [dbo].[ShareRide] WITH CHECK ADD CONSTRAINT [FK_ShareRide_RideShareId_RideShare] FOREIGN KEY ([RideShareId]) REFERENCES [dbo].[RideShare] ([RideShareId]);
ALTER TABLE [dbo].[RideLiveStatus] WITH CHECK ADD CONSTRAINT [FK_RideLiveStatus_RideShareId_RideShare] FOREIGN KEY ([RideShareId]) REFERENCES [dbo].[RideShare] ([RideShareId]);
ALTER TABLE [dbo].[RideLiveStatus] WITH CHECK ADD CONSTRAINT [FK_RideLiveStatus_BookingId_RideShareId_UserId_RideBooking] FOREIGN KEY ([BookingId], [RideShareId], [UserId]) REFERENCES [dbo].[RideBooking] ([BookingId], [RideShareId], [RiderUserId]);
ALTER TABLE [dbo].[BookingPickupEstimate] WITH CHECK ADD CONSTRAINT [FK_BookingPickupEstimate_BookingId_RideBooking] FOREIGN KEY ([BookingId]) REFERENCES [dbo].[RideBooking] ([BookingId]);
ALTER TABLE [dbo].[RideCostCalculation] WITH CHECK ADD CONSTRAINT [FK_RideCostCalculation_RequestId_RideRequest] FOREIGN KEY ([RequestId]) REFERENCES [dbo].[RideRequest] ([RequestId]);
ALTER TABLE [dbo].[RideMessage] WITH CHECK ADD CONSTRAINT [FK_RideMessage_BookingId_RideShareId_RideBooking] FOREIGN KEY ([BookingId], [RideShareId]) REFERENCES [dbo].[RideBooking] ([BookingId], [RideShareId]);
ALTER TABLE [dbo].[Preference] WITH CHECK ADD CONSTRAINT [FK_Preference_CreatedByUserId_User] FOREIGN KEY ([CreatedByUserId]) REFERENCES [dbo].[User] ([UserId]);
ALTER TABLE [dbo].[UserPreference] WITH CHECK ADD CONSTRAINT [FK_UserPreference_UserId_User] FOREIGN KEY ([UserId]) REFERENCES [dbo].[User] ([UserId]);
ALTER TABLE [dbo].[UserPreference] WITH CHECK ADD CONSTRAINT [FK_UserPreference_PreferenceId_Preference] FOREIGN KEY ([PreferenceId]) REFERENCES [dbo].[Preference] ([PreferenceId]);
ALTER TABLE [dbo].[JourneyPreference] WITH CHECK ADD CONSTRAINT [FK_JourneyPreference_PreferenceId_Preference] FOREIGN KEY ([PreferenceId]) REFERENCES [dbo].[Preference] ([PreferenceId]);
ALTER TABLE [dbo].[JourneyPreference] WITH CHECK ADD CONSTRAINT [FK_JourneyPreference_RiderTripPlanId_RiderTripPlan] FOREIGN KEY ([RiderTripPlanId]) REFERENCES [dbo].[RiderTripPlan] ([TripPlanId]);
ALTER TABLE [dbo].[JourneyPreference] WITH CHECK ADD CONSTRAINT [FK_JourneyPreference_RideShareId_RideShare] FOREIGN KEY ([RideShareId]) REFERENCES [dbo].[RideShare] ([RideShareId]);
ALTER TABLE [dbo].[RideRequest] WITH CHECK ADD CONSTRAINT [FK_RideRequest_InitiatedByUserId_User] FOREIGN KEY ([InitiatedByUserId]) REFERENCES [dbo].[User] ([UserId]);
COMMIT TRANSACTION;
