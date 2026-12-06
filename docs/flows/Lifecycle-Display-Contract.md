# Lifecycle display contract

GET /api/rides/{rideId}/lifecycle uses JWT authentication. The driver receives all ride bookings. A rider receives only their own bookings and booking events. Unrelated users receive 404.

The existing response gains driverName, driverProfileImageUrl and vehicle. Each passenger gains riderName, riderProfileImageUrl and seatNumbers. Nullable fields preserve missing legacy profile information. Image values are stored URLs and retain existing file authorization requirements.

Illustrative JSON fragment, alongside all existing lifecycle properties:

```json
{
  "rideShareId": 12,
  "driverName": "Talal",
  "driverProfileImageUrl": null,
  "vehicle": {
    "vehicleId": 6,
    "make": "Toyota",
    "model": "Corolla",
    "color": "White",
    "registrationNumber": "DEMO-123"
  },
  "passengers": [{
    "bookingId": 25,
    "riderName": "Hamid",
    "riderProfileImageUrl": null,
    "seatNumbers": [1]
  }]
}
```

RideSeat supplies numeric assigned seats. No seat-label configuration was found in the inspected mapped seat models/services. No physical seat label is invented. Released seats return an empty list because assignment history is not persisted on RideBooking.

The lifecycle GET controller declares its typed 200 response and 401/404 responses for generated OpenAPI documentation.
