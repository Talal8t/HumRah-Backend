# HumRah API endpoint inventory

Generated from actual compiled controller attributes. Presence does not prove live verification. Vehicle/auth-completion/journey-sharing routes are unavailable while schema flags are disabled.

Examples and activation contracts: [Completion guide](HUMRAH-COMPLETION.md). Existing requests: [HTTP file](../fyp_Humrah/fyp_Humrah.http).

| Method | Route | Parameters | Source action |
|---|---|---|---|
| DELETE | /api/auth/sessions/{sessionId:guid} | sessionId: Guid | AuthSessionsController.Revoke |
| DELETE | /api/groups/{groupId:int}/members/{memberUserId:int} | groupId: Int32, memberUserId: Int32 | GroupsController.Remove |
| DELETE | /api/Profile/emergency-contacts/{contactId:int} | contactId: Int32 | ProfileController.DeleteEmergencyContact |
| DELETE | /api/profile/saved-locations/{id:int} | id: Int32 | SavedPlacesController.DeleteLocation |
| DELETE | /api/profile/saved-routes/{id:int} | id: Int32 | SavedPlacesController.DeleteRoute |
| DELETE | /api/safety/shares/{shareId:int} | shareId: Int32 | JourneySharingController.Revoke |
| GET | /api/Auth/me |  | AuthController.GetCurrentUser |
| GET | /api/auth/sessions |  | AuthSessionsController.List |
| GET | /api/bookings |  | BookingController.GetMyBookings |
| GET | /api/bookings/{bookingId:int} | bookingId: Int32 | BookingController.GetBooking |
| GET | /api/driver-verification/status |  | DriverVerificationController.GetStatus |
| GET | /api/driver/documents |  | DriverDocumentsController.GetMyDocuments |
| GET | /api/driver/documents/{documentId:int} | documentId: Int32 | DriverDocumentsController.GetDocumentById |
| GET | /api/driver/documents/{documentId:int}/file | documentId: Int32 | DriverDocumentsController.GetDocumentFile |
| GET | /api/driver/rides |  | DriverRideController.GetMyRides |
| GET | /api/driver/rides/{rideId:int} | rideId: Int32 | DriverRideController.GetRideById |
| GET | /api/driver/rides/{rideId:int}/finances | rideId: Int32 | DriverFinancialSummaryController.GetFinances |
| GET | /api/driver/rides/estimate | distanceKm: Decimal | DriverRideController.EstimateCost |
| GET | /api/driver/vehicles |  | DriverVehiclesController.GetMyVehicles |
| GET | /api/driver/vehicles/{vehicleId:int} | vehicleId: Int32 | DriverVehiclesController.GetVehicleById |
| GET | /api/driver/vehicles/{vehicleId:int}/documents | vehicleId: Int32 | DriverVehiclesController.Documents |
| GET | /api/groups |  | GroupsController.Mine |
| GET | /api/groups/{groupId:int} | groupId: Int32 | GroupsController.Get |
| GET | /api/groups/{groupId:int}/routes | groupId: Int32 | GroupsController.Routes |
| GET | /api/groups/{groupId:int}/schedules | groupId: Int32 | GroupsController.Schedules |
| GET | /api/groups/{groupId:int}/schedules/{scheduleId:int}/occurrences | groupId: Int32, scheduleId: Int32, days: Int32 | GroupsController.Occurrences |
| GET | /api/groups/invitations |  | GroupsController.Invitations |
| GET | /api/locations/reverse | latitude: Nullable`1, longitude: Nullable`1 | LocationsController.ReverseGeocode |
| GET | /api/locations/search | query: String | LocationsController.Search |
| GET | /api/matching/driver/{rideId:int}/riders | rideId: Int32 | RideMatchingController.FindRiders |
| GET | /api/matching/rider/{tripPlanId:int}/rides | tripPlanId: Int32 | RideMatchingController.FindRides |
| GET | /api/messages/conversations | beforeBookingId: Nullable`1, take: Int32 | RideMessagingController.GetConversations |
| GET | /api/messages/rides/{rideId:int}/bookings/{bookingId:int} | rideId: Int32, bookingId: Int32, beforeId: Nullable`1, afterId: Nullable`1, take: Int32 | RideMessagingController.GetMessages |
| GET | /api/notifications | beforeId: Nullable`1, take: Int32 | NotificationController.Get |
| GET | /api/notifications/{id:int} | id: Int32 | NotificationController.GetById |
| GET | /api/notifications/unread-count |  | NotificationController.GetUnreadCount |
| GET | /api/profile/driver/activity |  | ProfileActivityController.GetDriverActivity |
| GET | /api/Profile/driver/journey-preferences |  | ProfileController.GetDriverJourneyPreferences |
| GET | /api/Profile/driver/preferences |  | ProfileController.GetDriverPreferences |
| GET | /api/Profile/emergency-contacts |  | ProfileController.GetEmergencyContacts |
| GET | /api/Profile/me |  | ProfileController.GetMyProfile |
| GET | /api/Profile/mode |  | ProfileController.GetMode |
| GET | /api/Profile/photo |  | ProfileController.GetProfilePhoto |
| GET | /api/profile/rider/activity |  | ProfileActivityController.GetRiderActivity |
| GET | /api/Profile/rider/preferences |  | ProfileController.GetRiderPreferences |
| GET | /api/profile/saved-locations |  | SavedPlacesController.Locations |
| GET | /api/profile/saved-locations/{id:int} | id: Int32 | SavedPlacesController.Location |
| GET | /api/profile/saved-routes |  | SavedPlacesController.Routes |
| GET | /api/profile/saved-routes/{id:int} | id: Int32 | SavedPlacesController.RouteById |
| GET | /api/ratings/bookings/{bookingId:int}/mine | bookingId: Int32 | RideRatingsController.GetMyRatingStatus |
| GET | /api/ride-requests | direction: String | RideRequestController.GetMyRequests |
| GET | /api/ride-requests/{requestId:int} | requestId: Int32 | RideRequestController.GetById |
| GET | /api/ride-requests/{requestId:int}/preview | requestId: Int32 | RideRequestController.Preview |
| GET | /api/rider/trip-plans |  | RiderTripPlanController.GetMyTripPlans |
| GET | /api/rider/trip-plans/{tripPlanId:int} | tripPlanId: Int32 | RiderTripPlanController.GetTripPlanById |
| GET | /api/rider/trip-plans/smoking-preference |  | RiderTripPlanController.GetSmokingPreference |
| GET | /api/rides/{rideId:int}/lifecycle | rideId: Int32 | RideLifecycleController.GetState |
| GET | /api/rides/{rideId:int}/tracking | rideId: Int32 | RideTrackingController.GetTracking |
| GET | /api/rides/{rideId:int}/tracking/navigation | rideId: Int32 | RideNavigationController.Get |
| GET | /api/rides/{rideId:int}/tracking/pickup-eta | rideId: Int32 | PickupEtaController.Get |
| GET | /api/routing/limits |  | RoutingController.GetLimits |
| GET | /api/safety/issues |  | SafetyController.MyIssues |
| GET | /api/safety/shares |  | JourneySharingController.List |
| GET | /api/tiles/{zoom:int}/{x:int}/{y:int}.pbf | zoom: Int32, x: Int32, y: Int32 | TilesController.GetTile |
| GET | /journey-share |  | JourneySharingController.Viewer |
| PATCH | /api/bookings/{bookingId:int}/cancel | bookingId: Int32 | BookingController.CancelBooking |
| PATCH | /api/driver/rides/{rideId:int}/cancel | rideId: Int32, request: CancelRideRequestDto | DriverRideController.CancelRide |
| PATCH | /api/messages/rides/{rideId:int}/bookings/{bookingId:int}/read | rideId: Int32, bookingId: Int32, input: MarkMessagesReadDto | RideMessagingController.MarkRead |
| PATCH | /api/notifications/{id:int}/acknowledge | id: Int32 | NotificationController.Acknowledge |
| PATCH | /api/notifications/{id:int}/read | id: Int32 | NotificationController.MarkRead |
| PATCH | /api/notifications/read-all |  | NotificationController.MarkAllRead |
| PATCH | /api/Profile/emergency-contacts/{contactId:int}/primary | contactId: Int32 | ProfileController.SetPrimaryEmergencyContact |
| PATCH | /api/ride-requests/{requestId:int}/cancel | requestId: Int32 | RideRequestController.Cancel |
| PATCH | /api/ride-requests/{requestId:int}/reject | requestId: Int32 | RideRequestController.Reject |
| PATCH | /api/rider/trip-plans/{tripPlanId:int}/cancel | tripPlanId: Int32 | RiderTripPlanController.CancelTripPlan |
| POST | /api/Auth/login | request: LoginRequestDto | AuthController.Login |
| POST | /api/auth/logout |  | AuthSessionsController.Logout |
| POST | /api/auth/logout-all |  | AuthSessionsController.LogoutAll |
| POST | /api/auth/recovery-code | input: RecoverySetupRequest | AuthSessionsController.Generate |
| POST | /api/auth/recovery/reset | input: RecoveryResetRequest | AuthSessionsController.Reset |
| POST | /api/auth/refresh | input: RefreshRequest | AuthSessionsController.Refresh |
| POST | /api/Auth/signup | request: SignupRequestDto | AuthController.Signup |
| POST | /api/bookings/requests/{requestId:int}/accept | requestId: Int32, input: AcceptBookingDto | BookingController.AcceptRequest |
| POST | /api/driver-verification/submit | request: DriverVerificationRequestDto | DriverVerificationController.Submit |
| POST | /api/driver/rides | request: PublishRideRequestDto | DriverRideController.PublishRide |
| POST | /api/driver/vehicles | input: RegisterVehicleDto | DriverVehiclesController.Register |
| POST | /api/driver/vehicles/{vehicleId:int}/{operation:regex(^(deactivate&#124;reactivate&#124;remove&#124;reverify)$)} | vehicleId: Int32, operation: String, input: VehicleStateDto | DriverVehiclesController.ChangeState |
| POST | /api/driver/vehicles/{vehicleId:int}/documents | vehicleId: Int32, input: VehicleDocumentUploadDto | DriverVehiclesController.UploadDocument |
| POST | /api/groups | input: CreateGroupDto | GroupsController.Create |
| POST | /api/groups/{groupId:int}/deactivate | groupId: Int32 | GroupsController.Deactivate |
| POST | /api/groups/{groupId:int}/invitations | groupId: Int32, input: GroupInviteDto | GroupsController.Invite |
| POST | /api/groups/{groupId:int}/leave | groupId: Int32 | GroupsController.Leave |
| POST | /api/groups/{groupId:int}/routes | groupId: Int32, input: CreateGroupRouteDto | GroupsController.CreateRoute |
| POST | /api/groups/{groupId:int}/routes/{routeId:int}/deactivate | groupId: Int32, routeId: Int32 | GroupsController.DeactivateRoute |
| POST | /api/groups/{groupId:int}/schedules | groupId: Int32, input: CreateGroupScheduleDto | GroupsController.CreateSchedule |
| POST | /api/groups/{groupId:int}/schedules/{scheduleId:int}/deactivate | groupId: Int32, scheduleId: Int32 | GroupsController.DeactivateSchedule |
| POST | /api/groups/invitations/{invitationId:int}/accept | invitationId: Int32 | GroupsController.Accept |
| POST | /api/groups/invitations/{invitationId:int}/reject | invitationId: Int32 | GroupsController.Reject |
| POST | /api/messages/rides/{rideId:int}/bookings/{bookingId:int} | rideId: Int32, bookingId: Int32, input: SendRideMessageDto | RideMessagingController.Send |
| POST | /api/Profile/email | request: UpdateEmailDto | ProfileController.AddEmail |
| POST | /api/Profile/emergency-contacts | request: AddEmergencyContactDto | ProfileController.AddEmergencyContact |
| POST | /api/Profile/phone | request: UpdatePhoneNumberDto | ProfileController.AddPhone |
| POST | /api/profile/saved-locations | input: SavedLocationInput | SavedPlacesController.CreateLocation |
| POST | /api/profile/saved-routes | input: SavedRouteInput | SavedPlacesController.CreateRoute |
| POST | /api/ratings/bookings/{bookingId:int} | bookingId: Int32, request: SubmitRideRatingDto | RideRatingsController.SubmitRating |
| POST | /api/ride-requests | request: CreateRideRequestDto | RideRequestController.Create |
| POST | /api/rider/trip-plans | request: CreateTripPlanDto | RiderTripPlanController.CreateTripPlan |
| POST | /api/rides/{rideId:int}/lifecycle/bookings/{bookingId:int}/arrive | rideId: Int32, bookingId: Int32 | RideLifecycleController.Arrive |
| POST | /api/rides/{rideId:int}/lifecycle/bookings/{bookingId:int}/drop-off | rideId: Int32, bookingId: Int32 | RideLifecycleController.Dropoff |
| POST | /api/rides/{rideId:int}/lifecycle/bookings/{bookingId:int}/no-show | rideId: Int32, bookingId: Int32 | RideLifecycleController.NoShow |
| POST | /api/rides/{rideId:int}/lifecycle/bookings/{bookingId:int}/pickup | rideId: Int32, bookingId: Int32 | RideLifecycleController.Pickup |
| POST | /api/rides/{rideId:int}/lifecycle/complete | rideId: Int32 | RideLifecycleController.Complete |
| POST | /api/rides/{rideId:int}/lifecycle/start | rideId: Int32 | RideLifecycleController.Start |
| POST | /api/rides/{rideId:int}/tracking/driver-stops/{stopId:int}/complete | rideId: Int32, stopId: Int32 | PickupEtaController.CompleteDriverStop |
| POST | /api/rides/{rideId:int}/tracking/location | rideId: Int32, request: LocationUpdateDto | RideTrackingController.UpdateLocation |
| POST | /api/rides/{rideId:int}/tracking/navigation/process | rideId: Int32 | RideNavigationController.Process |
| POST | /api/rides/{rideId:int}/tracking/pickup-eta/refresh | rideId: Int32 | PickupEtaController.Refresh |
| POST | /api/routing/routes | request: RouteRequestDto | RoutingController.GetRoutes |
| POST | /api/safety/rides/{rideId:int}/issues | rideId: Int32, input: IssueRequestDto | SafetyController.Report |
| POST | /api/safety/rides/{rideId:int}/shares | rideId: Int32, input: CreateJourneyShareDto | JourneySharingController.Create |
| POST | /api/safety/rides/{rideId:int}/sos | rideId: Int32, input: SosRequestDto | SafetyController.Sos |
| POST | /api/safety/shared-journeys/read | input: ReadJourneyShareDto | JourneySharingController.Read |
| PUT | /api/driver/rides/{rideId:int} | rideId: Int32, request: UpdateRideRequestDto | DriverRideController.UpdateRide |
| PUT | /api/driver/vehicles/{vehicleId:int} | vehicleId: Int32, request: UpdateVehicleDto | DriverVehiclesController.UpdateVehicle |
| PUT | /api/groups/{groupId:int} | groupId: Int32, input: CreateGroupDto | GroupsController.Update |
| PUT | /api/Profile/driver/preferences | request: SaveDriverPreferencesDto | ProfileController.SaveDriverPreferences |
| PUT | /api/Profile/email | request: UpdateEmailDto | ProfileController.UpdateEmail |
| PUT | /api/Profile/emergency-contacts/{contactId:int} | contactId: Int32, request: AddEmergencyContactDto | ProfileController.UpdateEmergencyContact |
| PUT | /api/Profile/mode | request: UpdateModeDto | ProfileController.UpdateMode |
| PUT | /api/Profile/password | request: ChangePasswordDto | ProfileController.ChangePassword |
| PUT | /api/Profile/personal | request: UpdatePersonalInfoDto | ProfileController.UpdatePersonalInfo |
| PUT | /api/Profile/phone | request: UpdatePhoneNumberDto | ProfileController.UpdatePhoneNumber |
| PUT | /api/Profile/photo | image: IFormFile | ProfileController.UploadProfilePhoto |
| PUT | /api/Profile/rider/preferences | request: SaveRiderPreferencesDto | ProfileController.SaveRiderPreferences |
| PUT | /api/profile/saved-locations/{id:int} | id: Int32, input: SavedLocationInput | SavedPlacesController.UpdateLocation |
| PUT | /api/profile/saved-routes/{id:int} | id: Int32, input: SavedRouteInput | SavedPlacesController.UpdateRoute |
| PUT | /api/rider/trip-plans/{tripPlanId:int} | tripPlanId: Int32, request: CreateTripPlanDto | RiderTripPlanController.UpdateTripPlan |
| PUT | /api/rides/{rideId:int}/tracking/sharing | rideId: Int32, request: LocationSharingDto | RideTrackingController.SetSharing |
