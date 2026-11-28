# HumRah Frontend Screen Comparison

Date: 23 November 2026

## Scope

This is a picture-only comparison, following the user’s clarification. It does not audit source code, navigation routes, backend connections or implementation completeness. “Screenshot Missing” means absent from the supplied pictures, never proof that a feature is missing from the application.

The checklist contains 91 comparison units. A unit can be a screen, a dialog, a scroll portion or a meaningful state. Screenshot counts are not counts of independent source files. Thirteen requested workflow units have no screenshot in any supplied framework set.

## Supplied evidence

- Original deck: `C:/Users/UC/Downloads/VehicleRideSharing(Final).pptx` (29 slides). Original cover and team slides remain. The final ERD slide 29 is removed. The old unlabelled prototype screenshot block is replaced by the three explicitly labelled supplied framework sets, rather than attributed to a framework without evidence.
- Flutter pictures: `D:/fyp_Humrah/docs/guides/Flutter.docx` (60 captioned screenshots).
- React Native pictures: `C:/Users/UC/Desktop/reactnative.pptx` (53 embedded screenshots).
- React.js pictures: `C:/Users/UC/Desktop/HumRah_ReactJS.pptx` (54 embedded screenshots). These are mobile-sized views of the supplied React.js deck. Phone framing does not prove React Native.
- Next.js: Not Available for Comparison. No Next.js picture set was supplied or identified in the referenced evidence. No artificial screenshot or blank framework slide is added.

## Counts

| Framework | Input pictures | Included distinct pictures or states | Screenshot gaps across 91 units | Visible issue or demo units |
|---|---:|---:|---:|---:|
| Flutter | 60 | 60 | 31 | 6 |
| React Native | 53 | 51 | 40 | 9 |
| React.js | 54 | 52 | 39 | 9 |
| Next.js | 0 | 0 | Not Available | Unable to Verify |

Implementation status for all frameworks: **Not assessed**. Missing/incomplete implementations cannot be counted from pictures. The last column counts visible errors, incomplete displayed data or explicit demo limitations, including valid protected-placeholder states. It is not a bug or missing implementation total.

## Comparison matrix

SP = Screenshot Present. SM = Screenshot Missing. NA = Not Available. None of these statuses asserts implemented code.

| Screen or state | Flutter | React Native | React.js | Next.js | Picture references |
|---|---|---|---|---|---|
| Splash | SP | SM | SP | NA | Flutter: Flutter.docx screen 1; React.js: HumRah_ReactJS.pptx slide 1 |
| Email login | SP | SP | SP | NA | Flutter: Flutter.docx screen 3; React Native: reactnative.pptx slide 1; React.js: HumRah_ReactJS.pptx slide 1 |
| Forgot password | SM | SM | SM | NA | No supplied screenshot |
| Phone login | SP | SP | SP | NA | Flutter: Flutter.docx screen 2; React Native: reactnative.pptx slide 1; React.js: HumRah_ReactJS.pptx slide 1 |
| Create account | SP | SP | SP | NA | Flutter: Flutter.docx screen 4; React Native: reactnative.pptx slide 1; React.js: HumRah_ReactJS.pptx slide 2 |
| Email signup | SP | SP | SP | NA | Flutter: Flutter.docx screen 6; React Native: reactnative.pptx slide 2; React.js: HumRah_ReactJS.pptx slide 2 |
| Phone signup | SP | SP | SP | NA | Flutter: Flutter.docx screen 5; React Native: reactnative.pptx slide 2; React.js: HumRah_ReactJS.pptx slide 2 |
| Password creation | SP | SP | SP | NA | Flutter: Flutter.docx screen 7; React Native: reactnative.pptx slide 3; React.js: HumRah_ReactJS.pptx slide 3 |
| Password mismatch | SP | SM | SM | NA | Flutter: Flutter.docx screen 8 |
| Emergency contact form | SP | SP | SP | NA | Flutter: Flutter.docx screen 11; React Native: reactnative.pptx slide 3; React.js: HumRah_ReactJS.pptx slide 4 |
| Gender selection | SP | SM | SM | NA | Flutter: Flutter.docx screen 10 |
| Profile setup | SP | SP | SP | NA | Flutter: Flutter.docx screen 9; React Native: reactnative.pptx slide 3; React.js: HumRah_ReactJS.pptx slide 4 |
| Choose mode | SP | SP | SP | NA | Flutter: Flutter.docx screen 12; React Native: reactnative.pptx slide 4; React.js: HumRah_ReactJS.pptx slide 4 |
| Authority and capacity dialog | SP | SM | SM | NA | Flutter: Flutter.docx screen 35 |
| Camera capture | SP | SM | SM | NA | Flutter: Flutter.docx screen 28 |
| CNIC photo upload | SP | SP | SP | NA | Flutter: Flutter.docx screen 37; React Native: reactnative.pptx slide 15; React.js: HumRah_ReactJS.pptx slide 15 |
| Document details | SM | SP | SP | NA | React Native: reactnative.pptx slide 14; React.js: HumRah_ReactJS.pptx slide 15 |
| Expiry date calendar | SP | SM | SM | NA | Flutter: Flutter.docx screen 30 |
| Expiry date entry | SP | SM | SM | NA | Flutter: Flutter.docx screen 31 |
| Identity and license checklist | SP | SP | SP | NA | Flutter: Flutter.docx screen 19; React Native: reactnative.pptx slide 14; React.js: HumRah_ReactJS.pptx slide 14 |
| Identity verification | SP | SP | SP | NA | Flutter: Flutter.docx screen 26; React Native: reactnative.pptx slide 4; React.js: HumRah_ReactJS.pptx slide 5 |
| License verification | SP | SP | SP | NA | Flutter: Flutter.docx screen 29; React Native: reactnative.pptx slide 5; React.js: HumRah_ReactJS.pptx slide 5 |
| Photo source selection | SP | SM | SM | NA | Flutter: Flutter.docx screen 27 |
| Protected document preview | SM | SP | SP | NA | React Native: reactnative.pptx slide 15; React.js: HumRah_ReactJS.pptx slide 15 |
| Registration document selected | SP | SP | SP | NA | Flutter: Flutter.docx screen 33; React Native: reactnative.pptx slide 5; React.js: HumRah_ReactJS.pptx slide 6 |
| Vehicle document checklist | SP | SM | SM | NA | Flutter: Flutter.docx screen 21 |
| Vehicle photos selected | SP | SM | SM | NA | Flutter: Flutter.docx screen 34 |
| Vehicle verification | SP | SP | SP | NA | Flutter: Flutter.docx screen 32; React Native: reactnative.pptx slide 5; React.js: HumRah_ReactJS.pptx slide 6 |
| Verification complete | SP | SM | SM | NA | Flutter: Flutter.docx screen 36 |
| Verification incomplete | SP | SP | SP | NA | Flutter: Flutter.docx screen 18; React Native: reactnative.pptx slide 14; React.js: HumRah_ReactJS.pptx slide 14 |
| Verification required dialog | SP | SP | SP | NA | Flutter: Flutter.docx screen 25; React Native: reactnative.pptx slide 4; React.js: HumRah_ReactJS.pptx slide 5 |
| Driver home and map | SP | SP | SP | NA | Flutter: Flutter.docx screen 15; React Native: reactnative.pptx slide 6; React.js: HumRah_ReactJS.pptx slide 6 |
| Driver navigation drawer | SP | SP | SP | NA | Flutter: Flutter.docx screen 16; React Native: reactnative.pptx slide 13; React.js: HumRah_ReactJS.pptx slide 13 |
| Road route error | SP | SM | SM | NA | Flutter: Flutter.docx screen 41 |
| Route and stopovers | SP | SP | SP | NA | Flutter: Flutter.docx screen 42; React Native: reactnative.pptx slide 6; React.js: HumRah_ReactJS.pptx slide 7 |
| Add vehicle | SM | SP | SP | NA | React Native: reactnative.pptx slide 16; React.js: HumRah_ReactJS.pptx slide 16 |
| Choose vehicle | SM | SP | SP | NA | React Native: reactnative.pptx slide 6; React.js: HumRah_ReactJS.pptx slide 7 |
| Edit vehicle | SM | SP | SP | NA | React Native: reactnative.pptx slide 16; React.js: HumRah_ReactJS.pptx slide 17 |
| My Vehicles empty | SP | SP | SP | NA | Flutter: Flutter.docx screen 20; React Native: reactnative.pptx slide 15; React.js: HumRah_ReactJS.pptx slide 16 |
| My Vehicles registered | SP | SM | SM | NA | Flutter: Flutter.docx screen 48 |
| Registration preview | SP | SM | SM | NA | Flutter: Flutter.docx screen 52 |
| Seats and luggage | SM | SP | SP | NA | React Native: reactnative.pptx slide 9; React.js: HumRah_ReactJS.pptx slide 7 |
| Vehicle details | SP | SP | SP | NA | Flutter: Flutter.docx screen 49; React Native: reactnative.pptx slide 16; React.js: HumRah_ReactJS.pptx slide 16 |
| Vehicle image preview | SP | SM | SM | NA | Flutter: Flutter.docx screen 51 |
| Vehicle photos | SP | SP | SP | NA | Flutter: Flutter.docx screen 39; React Native: reactnative.pptx slide 17; React.js: HumRah_ReactJS.pptx slide 17 |
| Vehicle photos dialog | SP | SM | SM | NA | Flutter: Flutter.docx screen 50 |
| Vehicle registration upload | SP | SM | SM | NA | Flutter: Flutter.docx screen 40 |
| Review and publish | SM | SP | SP | NA | React Native: reactnative.pptx slide 8; React.js: HumRah_ReactJS.pptx slide 8 |
| Ride details | SM | SP | SP | NA | React Native: reactnative.pptx slide 7; React.js: HumRah_ReactJS.pptx slide 8 |
| Ride preferences | SM | SP | SP | NA | React Native: reactnative.pptx slide 9; React.js: HumRah_ReactJS.pptx slide 8 |
| Driver My Rides | SM | SP | SP | NA | React Native: reactnative.pptx slide 13; React.js: HumRah_ReactJS.pptx slide 12 |
| Published ride cancellation | SM | SM | SM | NA | No supplied screenshot |
| Published ride details | SP | SM | SM | NA | Flutter: Flutter.docx screen 54 |
| Ride published | SP | SP | SP | NA | Flutter: Flutter.docx screen 53; React Native: reactnative.pptx slide 7; React.js: HumRah_ReactJS.pptx slide 9 |
| Requests awaiting fare | SP | SP | SP | NA | Flutter: Flutter.docx screen 55; React Native: reactnative.pptx slide 7; React.js: HumRah_ReactJS.pptx slide 9 |
| Accepted riders | SM | SP | SP | NA | React Native: reactnative.pptx slide 10; React.js: HumRah_ReactJS.pptx slide 9 |
| Fare approval error | SP | SM | SM | NA | Flutter: Flutter.docx screen 56 |
| Active Driver journey | SP | SP | SP | NA | Flutter: Flutter.docx screen 60; React Native: reactnative.pptx slide 11; React.js: HumRah_ReactJS.pptx slide 11 |
| Arrived at drop off | SM | SP | SP | NA | React Native: reactnative.pptx slide 11; React.js: HumRah_ReactJS.pptx slide 11 |
| Driver final destination | SM | SP | SP | NA | React Native: reactnative.pptx slide 12; React.js: HumRah_ReactJS.pptx slide 12 |
| Individual drop off summary | SM | SP | SP | NA | React Native: reactnative.pptx slide 12; React.js: HumRah_ReactJS.pptx slide 11 |
| Navigate to pickup | SP | SP | SP | NA | Flutter: Flutter.docx screen 57; React Native: reactnative.pptx slide 10; React.js: HumRah_ReactJS.pptx slide 10 |
| Ride completed summary | SM | SP | SP | NA | React Native: reactnative.pptx slide 12; React.js: HumRah_ReactJS.pptx slide 12 |
| Rider onboard | SP | SP | SP | NA | Flutter: Flutter.docx screen 59; React Native: reactnative.pptx slide 11; React.js: HumRah_ReactJS.pptx slide 10 |
| Waiting at pickup | SP | SP | SP | NA | Flutter: Flutter.docx screen 58; React Native: reactnative.pptx slide 10; React.js: HumRah_ReactJS.pptx slide 10 |
| Rider home | SP | SM | SM | NA | Flutter: Flutter.docx screen 13 |
| Rider navigation drawer | SP | SM | SM | NA | Flutter: Flutter.docx screen 14 |
| Rider ride search | SM | SM | SM | NA | No supplied screenshot |
| Matching ride results | SM | SM | SM | NA | No supplied screenshot |
| Rider ride details | SM | SM | SM | NA | No supplied screenshot |
| Join request | SM | SM | SM | NA | No supplied screenshot |
| Rider fare approval | SM | SM | SM | NA | No supplied screenshot |
| Booking confirmation | SM | SM | SM | NA | No supplied screenshot |
| Active Rider journey | SM | SM | SM | NA | No supplied screenshot |
| Rider GPS and ETA | SM | SM | SM | NA | No supplied screenshot |
| Ride history empty | SP | SP | SP | NA | Flutter: Flutter.docx screen 23; React Native: reactnative.pptx slide 18; React.js: HumRah_ReactJS.pptx slide 18 |
| Driver activity and ratings | SM | SP | SP | NA | React Native: reactnative.pptx slide 18; React.js: HumRah_ReactJS.pptx slide 18 |
| Rating submission | SM | SM | SM | NA | No supplied screenshot |
| Add phone number | SP | SM | SM | NA | Flutter: Flutter.docx screen 45 |
| Change email | SP | SM | SM | NA | Flutter: Flutter.docx screen 44 |
| Contact information | SP | SM | SM | NA | Flutter: Flutter.docx screen 46 |
| Personal information | SP | SM | SM | NA | Flutter: Flutter.docx screen 43 |
| Profile and Logout | SP | SP | SP | NA | Flutter: Flutter.docx screen 38; React Native: reactnative.pptx slide 8; React.js: HumRah_ReactJS.pptx slide 14 |
| Profile verification required | SP | SP | SP | NA | Flutter: Flutter.docx screen 17; React Native: reactnative.pptx slide 8; React.js: HumRah_ReactJS.pptx slide 13 |
| Emergency contacts | SP | SM | SM | NA | Flutter: Flutter.docx screen 47 |
| Driving preferences | SP | SP | SP | NA | Flutter: Flutter.docx screen 22; React Native: reactnative.pptx slide 17; React.js: HumRah_ReactJS.pptx slide 17 |
| Edit driving preferences | SM | SP | SP | NA | React Native: reactnative.pptx slide 17; React.js: HumRah_ReactJS.pptx slide 18 |
| Safety and security | SP | SM | SM | NA | Flutter: Flutter.docx screen 24 |
| Saved routes | SM | SM | SM | NA | No supplied screenshot |
| Invite riders to group | SM | SP | SP | NA | React Native: reactnative.pptx slide 13; React.js: HumRah_ReactJS.pptx slide 13 |
| Logout confirmation | SM | SM | SM | NA | No supplied screenshot |

## Equivalent coverage and differences

### Flutter pictures absent from React Native pictures

- Splash
- Password mismatch
- Gender selection
- Authority and capacity dialog
- Camera capture
- Expiry date calendar
- Expiry date entry
- Photo source selection
- Vehicle document checklist
- Vehicle photos selected
- Verification complete
- Road route error
- My Vehicles registered
- Registration preview
- Vehicle image preview
- Vehicle photos dialog
- Vehicle registration upload
- Published ride details
- Fare approval error
- Rider home
- Rider navigation drawer
- Add phone number
- Change email
- Contact information
- Personal information
- Emergency contacts
- Safety and security

### React Native pictures absent from Flutter pictures

- Document details
- Protected document preview
- Add vehicle
- Choose vehicle
- Edit vehicle
- Seats and luggage
- Review and publish
- Ride details
- Ride preferences
- Driver My Rides
- Accepted riders
- Arrived at drop off
- Driver final destination
- Individual drop off summary
- Ride completed summary
- Driver activity and ratings
- Edit driving preferences
- Invite riders to group

### React.js pictures absent from Flutter or React Native pictures

- Splash (absent from React Native)
- Document details (absent from Flutter)
- Protected document preview (absent from Flutter)
- Add vehicle (absent from Flutter)
- Choose vehicle (absent from Flutter)
- Edit vehicle (absent from Flutter)
- Seats and luggage (absent from Flutter)
- Review and publish (absent from Flutter)
- Ride details (absent from Flutter)
- Ride preferences (absent from Flutter)
- Driver My Rides (absent from Flutter)
- Accepted riders (absent from Flutter)
- Arrived at drop off (absent from Flutter)
- Driver final destination (absent from Flutter)
- Individual drop off summary (absent from Flutter)
- Ride completed summary (absent from Flutter)
- Driver activity and ratings (absent from Flutter)
- Edit driving preferences (absent from Flutter)
- Invite riders to group (absent from Flutter)

### Common to all three available picture sets

33 comparison units: Email login, Phone login, Create account, Email signup, Phone signup, Password creation, Emergency contact form, Profile setup, Choose mode, CNIC photo upload, Identity and license checklist, Identity verification, License verification, Registration document selected, Vehicle verification, Verification incomplete, Verification required dialog, Driver home and map, Driver navigation drawer, Route and stopovers, My Vehicles empty, Vehicle details, Vehicle photos, Ride published, Requests awaiting fare, Active Driver journey, Navigate to pickup, Rider onboard, Waiting at pickup, Ride history empty, Profile and Logout, Profile verification required, Driving preferences.

### No pictures in any available framework set

- Forgot password
- Published ride cancellation
- Rider ride search
- Matching ride results
- Rider ride details
- Join request
- Rider fare approval
- Booking confirmation
- Active Rider journey
- Rider GPS and ETA
- Rating submission
- Saved routes
- Logout confirmation

## Visible incomplete states and inconsistencies

A normal empty state is not automatically a missing feature. The following observations depend on displayed wording or data only. Screenshots may predate later fixes.

| Framework | Screen | Visible state | Evidence and interpretation |
|---|---|---|---|
| Flutter | Verification complete | Historical demo state | Verification screen says VERIFIED OFFLINE DEMO, not a production approval. Reference: Flutter.docx screen 36. |
| Flutter | Identity and license checklist | Inconsistent screenshots | Document checklist says Not added while later verification screen says complete. Reference: Flutter.docx screen 19. |
| Flutter | Vehicle details | Missing displayed data | Vehicle details display passenger capacity null. Reference: Flutter.docx screen 49. |
| Flutter | Road route error | Visible error | Unable to calculate road route. Reference: Flutter.docx screen 41. |
| Flutter | Fare approval error | Visible error | Acceptance shows fare_approval_required HTTP 409. Reference: Flutter.docx screen 56. |
| Flutter | Driving preferences | Empty and disabled | No preferences configured and Add Preferences disabled in supplied image. Reference: Flutter.docx screen 22. |
| React Native | Ride published | Demo label | Frontend demo only, simulated sample request and no live passengers. Reference: reactnative.pptx slide 7. |
| React Native | Incoming requests | Demo label | Sample UI data, no backend request. Reference: reactnative.pptx slide 7. |
| React Native | Accepted riders | Integration disclosure | Live ETA and passenger tracking require GPS and backend integration. Reference: reactnative.pptx slide 10. |
| React Native | Navigate to pickup | Prototype disclosure | Location, waiting and trip changes are not transmitted. Reference: reactnative.pptx slide 10. |
| React Native | Individual drop off summary | Prototype disclosure | Changes are not transmitted to real passengers. Reference: reactnative.pptx slide 12. |
| React Native | Protected document preview | Protected placeholder | Original document is not stored or displayed in this frontend demo. Reference: reactnative.pptx slide 15. |
| React Native | Vehicle photos | Local only disclosure | Photos are local previews and are not uploaded. Reference: reactnative.pptx slide 17. |
| React Native | Driving preferences | Session only disclosure | Choices are stored while the app remains open. Reference: reactnative.pptx slide 17. |
| React Native | Ride history | Server gap disclosure | Current demo rides are not synchronized to a server. Reference: reactnative.pptx slide 18. |
| React.js | Ride published | Demo label | Frontend demo only, sample request simulated, no live passengers. Reference: HumRah_ReactJS.pptx slide 9. |
| React.js | Incoming requests | Demo label | Sample UI data, no backend request. Reference: HumRah_ReactJS.pptx slide 9. |
| React.js | Accepted riders | Integration disclosure | Live ETA and passenger tracking require GPS and backend integration. Reference: HumRah_ReactJS.pptx slide 9. |
| React.js | Navigate to pickup | Prototype disclosure | Location, waiting and trip changes are not transmitted. Reference: HumRah_ReactJS.pptx slide 10. |
| React.js | Individual drop off summary | Prototype disclosure | Changes are not transmitted to real passengers. Reference: HumRah_ReactJS.pptx slide 11. |
| React.js | Protected document preview | Protected placeholder | Original document is not stored or displayed in this frontend demo. Reference: HumRah_ReactJS.pptx slide 15. |
| React.js | Vehicle photos | Local only disclosure | Photos are local previews and are not uploaded. Reference: HumRah_ReactJS.pptx slide 17. |
| React.js | Driving preferences | Session only disclosure | Choices are stored while the app remains open. Reference: HumRah_ReactJS.pptx slide 17. |
| React.js | Ride history | Server gap disclosure | Current demo rides are not synchronized to a server. Reference: HumRah_ReactJS.pptx slide 18. |

The Driver awaiting-fare screenshot and fare_approval_required error are not substitutes for a Rider fare-approval screenshot. An onboard confirmation page is distinct from the boarding confirmation dialog, which is not supplied as a Flutter screenshot. Driver completion and individual Rider drop-off also remain separate units.

## Duplicates and retained variations

- React Native: excluded image 6 (slide 2, password form using a phone identifier) because image 7 (slide 3, same password form using email) represents the same UI. Excluded image 25 (slide 9, same password form filled and validated). Retained the distinct profile and ride-detail scroll portions.
- React.js: excluded images 8 and 9 (slide 3, repeated password form and filled success variation). Image 7 represents that screen.
- Flutter: all 60 supplied captures represent separately captioned screens, dialogs, scroll portions or material states. Empty/registered vehicle states and verification-required/complete states remain separately identified.
- The original presentation contains design/prototype screens beyond the current screenshot sets. They are not counted as extra Flutter screenshots because the deck does not establish their framework. No original user file is overwritten.
- Cross-framework matching screens stay in each respective framework section because they are the subject of comparison. They are not duplicate slides.

## Picture inventory and exact extraction evidence

The source reference identifies the original document or PowerPoint slide. The asset is an unchanged extracted image. Captions remain editable in the final presentation.

| Framework | Screen caption | Source picture reference | Extracted asset |
|---|---|---|---|
| Flutter | Splash | Flutter.docx screen 1 | `D:/fyp_Humrah/docs/presentations/build/assets/flutter-01.png` |
| Flutter | Phone login | Flutter.docx screen 2 | `D:/fyp_Humrah/docs/presentations/build/assets/flutter-02.png` |
| Flutter | Email login | Flutter.docx screen 3 | `D:/fyp_Humrah/docs/presentations/build/assets/flutter-03.png` |
| Flutter | Create account | Flutter.docx screen 4 | `D:/fyp_Humrah/docs/presentations/build/assets/flutter-04.png` |
| Flutter | Phone signup | Flutter.docx screen 5 | `D:/fyp_Humrah/docs/presentations/build/assets/flutter-05.png` |
| Flutter | Email signup | Flutter.docx screen 6 | `D:/fyp_Humrah/docs/presentations/build/assets/flutter-06.png` |
| Flutter | Password creation | Flutter.docx screen 7 | `D:/fyp_Humrah/docs/presentations/build/assets/flutter-07.png` |
| Flutter | Password mismatch | Flutter.docx screen 8 | `D:/fyp_Humrah/docs/presentations/build/assets/flutter-08.png` |
| Flutter | Profile setup | Flutter.docx screen 9 | `D:/fyp_Humrah/docs/presentations/build/assets/flutter-09.png` |
| Flutter | Gender selection | Flutter.docx screen 10 | `D:/fyp_Humrah/docs/presentations/build/assets/flutter-10.png` |
| Flutter | Emergency contact form | Flutter.docx screen 11 | `D:/fyp_Humrah/docs/presentations/build/assets/flutter-11.png` |
| Flutter | Choose mode | Flutter.docx screen 12 | `D:/fyp_Humrah/docs/presentations/build/assets/flutter-12.png` |
| Flutter | Verification incomplete | Flutter.docx screen 18 | `D:/fyp_Humrah/docs/presentations/build/assets/flutter-18.png` |
| Flutter | Identity and license checklist | Flutter.docx screen 19 | `D:/fyp_Humrah/docs/presentations/build/assets/flutter-19.png` |
| Flutter | Vehicle document checklist | Flutter.docx screen 21 | `D:/fyp_Humrah/docs/presentations/build/assets/flutter-21.png` |
| Flutter | Verification required dialog | Flutter.docx screen 25 | `D:/fyp_Humrah/docs/presentations/build/assets/flutter-25.png` |
| Flutter | Identity verification | Flutter.docx screen 26 | `D:/fyp_Humrah/docs/presentations/build/assets/flutter-26.png` |
| Flutter | Photo source selection | Flutter.docx screen 27 | `D:/fyp_Humrah/docs/presentations/build/assets/flutter-27.png` |
| Flutter | Camera capture | Flutter.docx screen 28 | `D:/fyp_Humrah/docs/presentations/build/assets/flutter-28.png` |
| Flutter | License verification | Flutter.docx screen 29 | `D:/fyp_Humrah/docs/presentations/build/assets/flutter-29.png` |
| Flutter | Expiry date calendar | Flutter.docx screen 30 | `D:/fyp_Humrah/docs/presentations/build/assets/flutter-30.png` |
| Flutter | Expiry date entry | Flutter.docx screen 31 | `D:/fyp_Humrah/docs/presentations/build/assets/flutter-31.png` |
| Flutter | Vehicle verification | Flutter.docx screen 32 | `D:/fyp_Humrah/docs/presentations/build/assets/flutter-32.png` |
| Flutter | Registration document selected | Flutter.docx screen 33 | `D:/fyp_Humrah/docs/presentations/build/assets/flutter-33.png` |
| Flutter | Vehicle photos selected | Flutter.docx screen 34 | `D:/fyp_Humrah/docs/presentations/build/assets/flutter-34.png` |
| Flutter | Authority and capacity dialog | Flutter.docx screen 35 | `D:/fyp_Humrah/docs/presentations/build/assets/flutter-35.png` |
| Flutter | Verification complete | Flutter.docx screen 36 | `D:/fyp_Humrah/docs/presentations/build/assets/flutter-36.png` |
| Flutter | CNIC photo upload | Flutter.docx screen 37 | `D:/fyp_Humrah/docs/presentations/build/assets/flutter-37.png` |
| Flutter | Driver home and map | Flutter.docx screen 15 | `D:/fyp_Humrah/docs/presentations/build/assets/flutter-15.png` |
| Flutter | Driver navigation drawer | Flutter.docx screen 16 | `D:/fyp_Humrah/docs/presentations/build/assets/flutter-16.png` |
| Flutter | Road route error | Flutter.docx screen 41 | `D:/fyp_Humrah/docs/presentations/build/assets/flutter-41.png` |
| Flutter | Route and stopovers | Flutter.docx screen 42 | `D:/fyp_Humrah/docs/presentations/build/assets/flutter-42.png` |
| Flutter | My Vehicles empty | Flutter.docx screen 20 | `D:/fyp_Humrah/docs/presentations/build/assets/flutter-20.png` |
| Flutter | Vehicle photos | Flutter.docx screen 39 | `D:/fyp_Humrah/docs/presentations/build/assets/flutter-39.png` |
| Flutter | Vehicle registration upload | Flutter.docx screen 40 | `D:/fyp_Humrah/docs/presentations/build/assets/flutter-40.png` |
| Flutter | My Vehicles registered | Flutter.docx screen 48 | `D:/fyp_Humrah/docs/presentations/build/assets/flutter-48.png` |
| Flutter | Vehicle details | Flutter.docx screen 49 | `D:/fyp_Humrah/docs/presentations/build/assets/flutter-49.png` |
| Flutter | Vehicle photos dialog | Flutter.docx screen 50 | `D:/fyp_Humrah/docs/presentations/build/assets/flutter-50.png` |
| Flutter | Vehicle image preview | Flutter.docx screen 51 | `D:/fyp_Humrah/docs/presentations/build/assets/flutter-51.png` |
| Flutter | Registration preview | Flutter.docx screen 52 | `D:/fyp_Humrah/docs/presentations/build/assets/flutter-52.png` |
| Flutter | Ride published | Flutter.docx screen 53 | `D:/fyp_Humrah/docs/presentations/build/assets/flutter-53.png` |
| Flutter | Published ride details | Flutter.docx screen 54 | `D:/fyp_Humrah/docs/presentations/build/assets/flutter-54.png` |
| Flutter | Requests awaiting fare | Flutter.docx screen 55 | `D:/fyp_Humrah/docs/presentations/build/assets/flutter-55.png` |
| Flutter | Fare approval error | Flutter.docx screen 56 | `D:/fyp_Humrah/docs/presentations/build/assets/flutter-56.png` |
| Flutter | Navigate to pickup | Flutter.docx screen 57 | `D:/fyp_Humrah/docs/presentations/build/assets/flutter-57.png` |
| Flutter | Waiting at pickup | Flutter.docx screen 58 | `D:/fyp_Humrah/docs/presentations/build/assets/flutter-58.png` |
| Flutter | Rider onboard | Flutter.docx screen 59 | `D:/fyp_Humrah/docs/presentations/build/assets/flutter-59.png` |
| Flutter | Active Driver journey | Flutter.docx screen 60 | `D:/fyp_Humrah/docs/presentations/build/assets/flutter-60.png` |
| Flutter | Rider home | Flutter.docx screen 13 | `D:/fyp_Humrah/docs/presentations/build/assets/flutter-13.png` |
| Flutter | Rider navigation drawer | Flutter.docx screen 14 | `D:/fyp_Humrah/docs/presentations/build/assets/flutter-14.png` |
| Flutter | Ride history empty | Flutter.docx screen 23 | `D:/fyp_Humrah/docs/presentations/build/assets/flutter-23.png` |
| Flutter | Profile verification required | Flutter.docx screen 17 | `D:/fyp_Humrah/docs/presentations/build/assets/flutter-17.png` |
| Flutter | Profile and Logout | Flutter.docx screen 38 | `D:/fyp_Humrah/docs/presentations/build/assets/flutter-38.png` |
| Flutter | Personal information | Flutter.docx screen 43 | `D:/fyp_Humrah/docs/presentations/build/assets/flutter-43.png` |
| Flutter | Change email | Flutter.docx screen 44 | `D:/fyp_Humrah/docs/presentations/build/assets/flutter-44.png` |
| Flutter | Add phone number | Flutter.docx screen 45 | `D:/fyp_Humrah/docs/presentations/build/assets/flutter-45.png` |
| Flutter | Contact information | Flutter.docx screen 46 | `D:/fyp_Humrah/docs/presentations/build/assets/flutter-46.png` |
| Flutter | Emergency contacts | Flutter.docx screen 47 | `D:/fyp_Humrah/docs/presentations/build/assets/flutter-47.png` |
| Flutter | Driving preferences | Flutter.docx screen 22 | `D:/fyp_Humrah/docs/presentations/build/assets/flutter-22.png` |
| Flutter | Safety and security | Flutter.docx screen 24 | `D:/fyp_Humrah/docs/presentations/build/assets/flutter-24.png` |
| React Native | Email login | reactnative.pptx slide 1 | `D:/fyp_Humrah/docs/presentations/build/assets/rn-s1-image1.png` |
| React Native | Phone login | reactnative.pptx slide 1 | `D:/fyp_Humrah/docs/presentations/build/assets/rn-s1-image2.png` |
| React Native | Create account | reactnative.pptx slide 1 | `D:/fyp_Humrah/docs/presentations/build/assets/rn-s1-image3.png` |
| React Native | Email signup | reactnative.pptx slide 2 | `D:/fyp_Humrah/docs/presentations/build/assets/rn-s2-image4.png` |
| React Native | Phone signup | reactnative.pptx slide 2 | `D:/fyp_Humrah/docs/presentations/build/assets/rn-s2-image5.png` |
| React Native | Password creation | reactnative.pptx slide 3 | `D:/fyp_Humrah/docs/presentations/build/assets/rn-s3-image7.png` |
| React Native | Profile setup | reactnative.pptx slide 3 | `D:/fyp_Humrah/docs/presentations/build/assets/rn-s3-image8.png` |
| React Native | Emergency contact form | reactnative.pptx slide 3 | `D:/fyp_Humrah/docs/presentations/build/assets/rn-s3-image9.png` |
| React Native | Choose mode | reactnative.pptx slide 4 | `D:/fyp_Humrah/docs/presentations/build/assets/rn-s4-image10.png` |
| React Native | Verification eligibility | reactnative.pptx slide 4 | `D:/fyp_Humrah/docs/presentations/build/assets/rn-s4-image11.png` |
| React Native | Identity verification | reactnative.pptx slide 4 | `D:/fyp_Humrah/docs/presentations/build/assets/rn-s4-image12.png` |
| React Native | License verification | reactnative.pptx slide 5 | `D:/fyp_Humrah/docs/presentations/build/assets/rn-s5-image13.png` |
| React Native | Vehicle verification | reactnative.pptx slide 5 | `D:/fyp_Humrah/docs/presentations/build/assets/rn-s5-image14.png` |
| React Native | Vehicle documents and photos | reactnative.pptx slide 5 | `D:/fyp_Humrah/docs/presentations/build/assets/rn-s5-image15.png` |
| React Native | Verification status | reactnative.pptx slide 14 | `D:/fyp_Humrah/docs/presentations/build/assets/rn-s14-image40.png` |
| React Native | Documents and licenses | reactnative.pptx slide 14 | `D:/fyp_Humrah/docs/presentations/build/assets/rn-s14-image41.png` |
| React Native | Document details | reactnative.pptx slide 14 | `D:/fyp_Humrah/docs/presentations/build/assets/rn-s14-image42.png` |
| React Native | Upload document | reactnative.pptx slide 15 | `D:/fyp_Humrah/docs/presentations/build/assets/rn-s15-image43.png` |
| React Native | Protected document preview | reactnative.pptx slide 15 | `D:/fyp_Humrah/docs/presentations/build/assets/rn-s15-image44.png` |
| React Native | Driver home and map | reactnative.pptx slide 6 | `D:/fyp_Humrah/docs/presentations/build/assets/rn-s6-image18.png` |
| React Native | Driver navigation drawer | reactnative.pptx slide 13 | `D:/fyp_Humrah/docs/presentations/build/assets/rn-s13-image39.png` |
| React Native | Route and stopovers | reactnative.pptx slide 6 | `D:/fyp_Humrah/docs/presentations/build/assets/rn-s6-image17.png` |
| React Native | Choose vehicle | reactnative.pptx slide 6 | `D:/fyp_Humrah/docs/presentations/build/assets/rn-s6-image16.png` |
| React Native | Seats and luggage | reactnative.pptx slide 9 | `D:/fyp_Humrah/docs/presentations/build/assets/rn-s9-image26.png` |
| React Native | My Vehicles | reactnative.pptx slide 15 | `D:/fyp_Humrah/docs/presentations/build/assets/rn-s15-image45.png` |
| React Native | Vehicle details | reactnative.pptx slide 16 | `D:/fyp_Humrah/docs/presentations/build/assets/rn-s16-image46.png` |
| React Native | Add vehicle | reactnative.pptx slide 16 | `D:/fyp_Humrah/docs/presentations/build/assets/rn-s16-image47.png` |
| React Native | Edit vehicle | reactnative.pptx slide 16 | `D:/fyp_Humrah/docs/presentations/build/assets/rn-s16-image48.png` |
| React Native | Vehicle photos | reactnative.pptx slide 17 | `D:/fyp_Humrah/docs/presentations/build/assets/rn-s17-image49.png` |
| React Native | Ride details | reactnative.pptx slide 7 | `D:/fyp_Humrah/docs/presentations/build/assets/rn-s7-image19.png` |
| React Native | Review and publish | reactnative.pptx slide 8 | `D:/fyp_Humrah/docs/presentations/build/assets/rn-s8-image22.png` |
| React Native | Ride preferences | reactnative.pptx slide 9 | `D:/fyp_Humrah/docs/presentations/build/assets/rn-s9-image27.png` |
| React Native | Ride published | reactnative.pptx slide 7 | `D:/fyp_Humrah/docs/presentations/build/assets/rn-s7-image20.png` |
| React Native | Driver My Rides | reactnative.pptx slide 13 | `D:/fyp_Humrah/docs/presentations/build/assets/rn-s13-image37.png` |
| React Native | Incoming requests | reactnative.pptx slide 7 | `D:/fyp_Humrah/docs/presentations/build/assets/rn-s7-image21.png` |
| React Native | Accepted riders | reactnative.pptx slide 10 | `D:/fyp_Humrah/docs/presentations/build/assets/rn-s10-image28.png` |
| React Native | Navigate to pickup | reactnative.pptx slide 10 | `D:/fyp_Humrah/docs/presentations/build/assets/rn-s10-image29.png` |
| React Native | Waiting at pickup | reactnative.pptx slide 10 | `D:/fyp_Humrah/docs/presentations/build/assets/rn-s10-image30.png` |
| React Native | Rider onboard | reactnative.pptx slide 11 | `D:/fyp_Humrah/docs/presentations/build/assets/rn-s11-image31.png` |
| React Native | Active Driver journey | reactnative.pptx slide 11 | `D:/fyp_Humrah/docs/presentations/build/assets/rn-s11-image32.png` |
| React Native | Arrived at drop off | reactnative.pptx slide 11 | `D:/fyp_Humrah/docs/presentations/build/assets/rn-s11-image33.png` |
| React Native | Individual drop off summary | reactnative.pptx slide 12 | `D:/fyp_Humrah/docs/presentations/build/assets/rn-s12-image34.png` |
| React Native | Driver final destination | reactnative.pptx slide 12 | `D:/fyp_Humrah/docs/presentations/build/assets/rn-s12-image35.png` |
| React Native | Ride completed summary | reactnative.pptx slide 12 | `D:/fyp_Humrah/docs/presentations/build/assets/rn-s12-image36.png` |
| React Native | Ride history | reactnative.pptx slide 18 | `D:/fyp_Humrah/docs/presentations/build/assets/rn-s18-image53.png` |
| React Native | Driver activity and ratings | reactnative.pptx slide 18 | `D:/fyp_Humrah/docs/presentations/build/assets/rn-s18-image52.png` |
| React Native | Profile | reactnative.pptx slide 8 | `D:/fyp_Humrah/docs/presentations/build/assets/rn-s8-image23.png` |
| React Native | Profile account options | reactnative.pptx slide 8 | `D:/fyp_Humrah/docs/presentations/build/assets/rn-s8-image24.png` |
| React Native | Driving preferences | reactnative.pptx slide 17 | `D:/fyp_Humrah/docs/presentations/build/assets/rn-s17-image50.png` |
| React Native | Edit driving preferences | reactnative.pptx slide 17 | `D:/fyp_Humrah/docs/presentations/build/assets/rn-s17-image51.png` |
| React Native | Invite riders to group | reactnative.pptx slide 13 | `D:/fyp_Humrah/docs/presentations/build/assets/rn-s13-image38.png` |
| React.js | Splash | HumRah_ReactJS.pptx slide 1 | `D:/fyp_Humrah/docs/presentations/build/assets/react-s1-image54.png` |
| React.js | Email login | HumRah_ReactJS.pptx slide 1 | `D:/fyp_Humrah/docs/presentations/build/assets/react-s1-image55.png` |
| React.js | Phone login | HumRah_ReactJS.pptx slide 1 | `D:/fyp_Humrah/docs/presentations/build/assets/react-s1-image56.png` |
| React.js | Create account | HumRah_ReactJS.pptx slide 2 | `D:/fyp_Humrah/docs/presentations/build/assets/react-s2-image57.png` |
| React.js | Email signup | HumRah_ReactJS.pptx slide 2 | `D:/fyp_Humrah/docs/presentations/build/assets/react-s2-image58.png` |
| React.js | Phone signup | HumRah_ReactJS.pptx slide 2 | `D:/fyp_Humrah/docs/presentations/build/assets/react-s2-image59.png` |
| React.js | Password creation | HumRah_ReactJS.pptx slide 3 | `D:/fyp_Humrah/docs/presentations/build/assets/react-s3-image60.png` |
| React.js | Profile setup | HumRah_ReactJS.pptx slide 4 | `D:/fyp_Humrah/docs/presentations/build/assets/react-s4-image62.png` |
| React.js | Emergency contact form | HumRah_ReactJS.pptx slide 4 | `D:/fyp_Humrah/docs/presentations/build/assets/react-s4-image63.png` |
| React.js | Choose mode | HumRah_ReactJS.pptx slide 4 | `D:/fyp_Humrah/docs/presentations/build/assets/react-s4-image64.png` |
| React.js | Verification eligibility | HumRah_ReactJS.pptx slide 5 | `D:/fyp_Humrah/docs/presentations/build/assets/react-s5-image65.png` |
| React.js | Identity verification | HumRah_ReactJS.pptx slide 5 | `D:/fyp_Humrah/docs/presentations/build/assets/react-s5-image66.png` |
| React.js | License verification | HumRah_ReactJS.pptx slide 5 | `D:/fyp_Humrah/docs/presentations/build/assets/react-s5-image67.png` |
| React.js | Vehicle verification | HumRah_ReactJS.pptx slide 6 | `D:/fyp_Humrah/docs/presentations/build/assets/react-s6-image68.png` |
| React.js | Vehicle documents and photos | HumRah_ReactJS.pptx slide 6 | `D:/fyp_Humrah/docs/presentations/build/assets/react-s6-image69.png` |
| React.js | Verification status | HumRah_ReactJS.pptx slide 14 | `D:/fyp_Humrah/docs/presentations/build/assets/react-s14-image93.png` |
| React.js | Documents and licenses | HumRah_ReactJS.pptx slide 14 | `D:/fyp_Humrah/docs/presentations/build/assets/react-s14-image94.png` |
| React.js | Document details | HumRah_ReactJS.pptx slide 15 | `D:/fyp_Humrah/docs/presentations/build/assets/react-s15-image95.png` |
| React.js | Upload document | HumRah_ReactJS.pptx slide 15 | `D:/fyp_Humrah/docs/presentations/build/assets/react-s15-image96.png` |
| React.js | Protected document preview | HumRah_ReactJS.pptx slide 15 | `D:/fyp_Humrah/docs/presentations/build/assets/react-s15-image97.png` |
| React.js | Driver home and map | HumRah_ReactJS.pptx slide 6 | `D:/fyp_Humrah/docs/presentations/build/assets/react-s6-image70.png` |
| React.js | Driver navigation drawer | HumRah_ReactJS.pptx slide 13 | `D:/fyp_Humrah/docs/presentations/build/assets/react-s13-image90.png` |
| React.js | Route and stopovers | HumRah_ReactJS.pptx slide 7 | `D:/fyp_Humrah/docs/presentations/build/assets/react-s7-image72.png` |
| React.js | Choose vehicle | HumRah_ReactJS.pptx slide 7 | `D:/fyp_Humrah/docs/presentations/build/assets/react-s7-image71.png` |
| React.js | Seats and luggage | HumRah_ReactJS.pptx slide 7 | `D:/fyp_Humrah/docs/presentations/build/assets/react-s7-image73.png` |
| React.js | My Vehicles | HumRah_ReactJS.pptx slide 16 | `D:/fyp_Humrah/docs/presentations/build/assets/react-s16-image98.png` |
| React.js | Vehicle details | HumRah_ReactJS.pptx slide 16 | `D:/fyp_Humrah/docs/presentations/build/assets/react-s16-image99.png` |
| React.js | Add vehicle | HumRah_ReactJS.pptx slide 16 | `D:/fyp_Humrah/docs/presentations/build/assets/react-s16-image100.png` |
| React.js | Edit vehicle | HumRah_ReactJS.pptx slide 17 | `D:/fyp_Humrah/docs/presentations/build/assets/react-s17-image101.png` |
| React.js | Vehicle photos | HumRah_ReactJS.pptx slide 17 | `D:/fyp_Humrah/docs/presentations/build/assets/react-s17-image102.png` |
| React.js | Ride details | HumRah_ReactJS.pptx slide 8 | `D:/fyp_Humrah/docs/presentations/build/assets/react-s8-image74.png` |
| React.js | Ride preferences | HumRah_ReactJS.pptx slide 8 | `D:/fyp_Humrah/docs/presentations/build/assets/react-s8-image75.png` |
| React.js | Review and publish | HumRah_ReactJS.pptx slide 8 | `D:/fyp_Humrah/docs/presentations/build/assets/react-s8-image76.png` |
| React.js | Ride published | HumRah_ReactJS.pptx slide 9 | `D:/fyp_Humrah/docs/presentations/build/assets/react-s9-image77.png` |
| React.js | Driver My Rides | HumRah_ReactJS.pptx slide 12 | `D:/fyp_Humrah/docs/presentations/build/assets/react-s12-image88.png` |
| React.js | Incoming requests | HumRah_ReactJS.pptx slide 9 | `D:/fyp_Humrah/docs/presentations/build/assets/react-s9-image78.png` |
| React.js | Accepted riders | HumRah_ReactJS.pptx slide 9 | `D:/fyp_Humrah/docs/presentations/build/assets/react-s9-image79.png` |
| React.js | Navigate to pickup | HumRah_ReactJS.pptx slide 10 | `D:/fyp_Humrah/docs/presentations/build/assets/react-s10-image80.png` |
| React.js | Waiting at pickup | HumRah_ReactJS.pptx slide 10 | `D:/fyp_Humrah/docs/presentations/build/assets/react-s10-image81.png` |
| React.js | Rider onboard | HumRah_ReactJS.pptx slide 10 | `D:/fyp_Humrah/docs/presentations/build/assets/react-s10-image82.png` |
| React.js | Active Driver journey | HumRah_ReactJS.pptx slide 11 | `D:/fyp_Humrah/docs/presentations/build/assets/react-s11-image83.png` |
| React.js | Arrived at drop off | HumRah_ReactJS.pptx slide 11 | `D:/fyp_Humrah/docs/presentations/build/assets/react-s11-image84.png` |
| React.js | Individual drop off summary | HumRah_ReactJS.pptx slide 11 | `D:/fyp_Humrah/docs/presentations/build/assets/react-s11-image85.png` |
| React.js | Driver final destination | HumRah_ReactJS.pptx slide 12 | `D:/fyp_Humrah/docs/presentations/build/assets/react-s12-image86.png` |
| React.js | Ride completed summary | HumRah_ReactJS.pptx slide 12 | `D:/fyp_Humrah/docs/presentations/build/assets/react-s12-image87.png` |
| React.js | Ride history | HumRah_ReactJS.pptx slide 18 | `D:/fyp_Humrah/docs/presentations/build/assets/react-s18-image106.png` |
| React.js | Driver activity and ratings | HumRah_ReactJS.pptx slide 18 | `D:/fyp_Humrah/docs/presentations/build/assets/react-s18-image105.png` |
| React.js | Profile | HumRah_ReactJS.pptx slide 13 | `D:/fyp_Humrah/docs/presentations/build/assets/react-s13-image91.png` |
| React.js | Profile account options | HumRah_ReactJS.pptx slide 14 | `D:/fyp_Humrah/docs/presentations/build/assets/react-s14-image92.png` |
| React.js | Driving preferences | HumRah_ReactJS.pptx slide 17 | `D:/fyp_Humrah/docs/presentations/build/assets/react-s17-image103.png` |
| React.js | Edit driving preferences | HumRah_ReactJS.pptx slide 18 | `D:/fyp_Humrah/docs/presentations/build/assets/react-s18-image104.png` |
| React.js | Invite riders to group | HumRah_ReactJS.pptx slide 13 | `D:/fyp_Humrah/docs/presentations/build/assets/react-s13-image89.png` |

## Recommended next screenshots

1. Capture the Rider search, matching, details, join, fare approval and confirmed booking sequence for each framework.
2. Capture active Rider tracking and its GPS/ETA state. The supplied Driver map is not a Rider tracking screenshot.
3. Add cancellation, rating submission and populated history screens.
4. Capture Flutter vehicle selection, seat configuration, ride review, final destination and completion to match React Native and React.js visual coverage.
5. Add React Native splash and React Native/React.js personal/contact/emergency-management captures if those views exist.
6. Refresh Flutter captures that show route errors, fare errors, null capacity and contradictory verification/document states after checking the current app.
7. Supply a separately identified Next.js picture set before comparing it.

## Output and verification

Final deck: `D:/fyp_Humrah/docs/presentations/output/HumRah_Frontend_Comparison_Final.pptx`

- PASS: 63 final slides. Flutter slides 3 to 22, React Native 23 to 39, React.js 40 to 57, comparison 58 to 63.
- PASS: 163 original embedded screenshot assets preserved byte for byte (Flutter 60, React Native 51, React.js 52).
- PASS: every screenshot slide contains 2 or 3 pictures. Aspect ratio check found zero distortions.
- PASS: no ERD or database relationship slide remains in the final deck.
- PASS: package integrity, required dimensions, heading geometry, font policy and three native comparison tables.
- PASS: first-party engine re-import of the exact final PPTX.
- PASS: all 63 final engine-rendered slides reviewed for labels and layout.
- PASS: native PowerPoint read-only open, 63 slides and five named sections. Native PDF export also succeeded through SaveAs.
- PASS: original source files preserved. Final edits saved to a separate output file.
- NOT RUN: implementation, route or live backend verification, intentionally outside the clarified picture-only scope.
- NOT AVAILABLE: Next.js comparison, because no corresponding picture set is available.

The initial Spaces connection reported no compatible local editing runtime. The delivered PPTX is the validated local fallback. A COM ExportAsFixedFormat attempt failed because of argument conversion; the compatible SaveAs PDF method succeeded. These rendering mechanics do not affect the delivered deck.