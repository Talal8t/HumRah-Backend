# HumRah Frontend Picture Comparison with Next.js and Figma

Date: 23 November 2026

## Picture-only scope and removal rule

This revision compares pictures only. No code implementation, navigation or backend status is inferred. The original and previous final presentations remain preserved.

Filtering rule: remove a normalized screen/dialog/state unit if its pictures appear in only one technology. Screens appearing in two or more technologies remain once per distinct supplied view in their technology sections. A screen can have alternative login modes, scroll portions or meaningful states, so picture totals are not counts of source files.

Figma is a separate reference section and does not count as a fifth technology for the shared-screen rule. All 26 original application mockup slides return after Next.js. The original ERD slide remains excluded.

## Final slide order

| Section | Slides | Included pictures |
|---|---|---:|
| Original cover and team | 1 to 2 | 1 cover image |
| Flutter | 3 to 14 | 35 |
| React Native | 15 to 31 | 51 |
| React.js | 32 to 49 | 52 |
| Next.js | 50 to 56 | 20 |
| Figma section introduction | 57 | 0 |
| Original Figma mockups | 58 to 83 | 86 |
| Picture comparison | 84 to 87 | 0 |

Technology screenshots: 158. Figma mockup pictures: 86 across 26 original slides. Final presentation: 87 slides.

## Inputs and exclusions

| Technology | Raw pictures | Redundant variants removed | Singleton pictures removed | Included |
|---|---:|---:|---:|---:|
| Flutter | 60 | 0 | 25 | 35 |
| React Native | 53 | 2 | 0 | 51 |
| React.js | 54 | 2 | 0 | 52 |
| Next.js | 26 | 1 | 5 | 20 |

There are 82 normalized units in the supplied technology pictures. 29 occur in one technology and are excluded from the technology sections. The 30 excluded pictures represent those units; Next.js forgot-password email and phone captures share one unit.

The previous four redundant password-form variants stay omitted. In Next.js, image index 17 in the extraction inventory is a cropped version of the password screen and is omitted in favor of the complete image index 16. Original files are not deleted.

## Picture sources

- Flutter: `D:/fyp_Humrah/docs/guides/Flutter.docx`
- React Native: `C:/Users/UC/Desktop/reactnative.pptx`
- React.js: `C:/Users/UC/Desktop/HumRah_ReactJS.pptx`
- Next.js: `C:/Users/UC/Desktop/nextjs/`
- Original Figma mockups and cover: `C:/Users/UC/Downloads/VehicleRideSharing(Final).pptx`, slides 1 to 28. Slide 29 is the removed ERD.

## Full picture comparison

Present and absent describe the supplied picture sets, including pictures excluded by the singleton filter. They do not describe code implementation.

| Screen or state | Flutter | React Native | React.js | Next.js | Final technology-section treatment |
|---|---|---|---|---|---|
| Splash | Present | Absent | Present | Absent | Included |
| Email login | Present | Present | Present | Present | Included |
| Forgot password email | Absent | Absent | Absent | Present | Singleton excluded |
| Phone login | Present | Present | Present | Present | Included |
| Create account | Present | Present | Present | Present | Included |
| Email signup | Present | Present | Present | Present | Included |
| Phone signup | Present | Present | Present | Present | Included |
| Password creation | Present | Present | Present | Present | Included |
| Password mismatch | Present | Absent | Absent | Absent | Singleton excluded |
| Emergency contact form | Present | Present | Present | Absent | Included |
| Gender selection | Present | Absent | Absent | Absent | Singleton excluded |
| Profile setup | Present | Present | Present | Absent | Included |
| Choose mode | Present | Present | Present | Present | Included |
| Authority and capacity dialog | Present | Absent | Absent | Absent | Singleton excluded |
| Camera capture | Present | Absent | Absent | Absent | Singleton excluded |
| CNIC photo upload | Present | Present | Present | Absent | Included |
| Document details | Absent | Present | Present | Absent | Included |
| Expiry date calendar | Present | Absent | Absent | Absent | Singleton excluded |
| Expiry date entry | Present | Absent | Absent | Absent | Singleton excluded |
| Identity and license checklist | Present | Present | Present | Absent | Included |
| Identity verification | Present | Present | Present | Present | Included |
| License verification | Present | Present | Present | Present | Included |
| Photo source selection | Present | Absent | Absent | Absent | Singleton excluded |
| Protected document preview | Absent | Present | Present | Absent | Included |
| Registration document selected | Present | Present | Present | Absent | Included |
| Vehicle document checklist | Present | Absent | Absent | Absent | Singleton excluded |
| Vehicle photos selected | Present | Absent | Absent | Absent | Singleton excluded |
| Vehicle verification | Present | Present | Present | Present | Included |
| Verification complete | Present | Absent | Absent | Present | Included |
| Verification incomplete | Present | Present | Present | Absent | Included |
| Verification required dialog | Present | Present | Present | Absent | Included |
| Driver home and map | Present | Present | Present | Present | Included |
| Driver navigation drawer | Present | Present | Present | Absent | Included |
| Road route error | Present | Absent | Absent | Absent | Singleton excluded |
| Route and stopovers | Present | Present | Present | Present | Included |
| Add vehicle | Absent | Present | Present | Absent | Included |
| Choose vehicle | Absent | Present | Present | Present | Included |
| Edit vehicle | Absent | Present | Present | Absent | Included |
| My Vehicles empty | Present | Present | Present | Absent | Included |
| My Vehicles registered | Present | Absent | Absent | Absent | Singleton excluded |
| Registration preview | Present | Absent | Absent | Absent | Singleton excluded |
| Seats and luggage | Absent | Present | Present | Absent | Included |
| Vehicle details | Present | Present | Present | Absent | Included |
| Vehicle image preview | Present | Absent | Absent | Absent | Singleton excluded |
| Vehicle photos | Present | Present | Present | Absent | Included |
| Vehicle photos dialog | Present | Absent | Absent | Absent | Singleton excluded |
| Vehicle registration upload | Present | Absent | Absent | Absent | Singleton excluded |
| Review and publish | Absent | Present | Present | Present | Included |
| Ride details | Absent | Present | Present | Present | Included |
| Ride preferences | Absent | Present | Present | Absent | Included |
| Driver My Rides | Absent | Present | Present | Present | Included |
| Published ride details | Present | Absent | Absent | Absent | Singleton excluded |
| Ride published | Present | Present | Present | Present | Included |
| Requests awaiting fare | Present | Present | Present | Present | Included |
| Accepted riders | Absent | Present | Present | Present | Included |
| Fare approval error | Present | Absent | Absent | Absent | Singleton excluded |
| Request accepted dialog | Absent | Absent | Absent | Present | Singleton excluded |
| Active Driver journey | Present | Present | Present | Absent | Included |
| Arrived at drop off | Absent | Present | Present | Absent | Included |
| Driver final destination | Absent | Present | Present | Absent | Included |
| Individual drop off summary | Absent | Present | Present | Absent | Included |
| Navigate to pickup | Present | Present | Present | Absent | Included |
| Ride completed summary | Absent | Present | Present | Absent | Included |
| Rider onboard | Present | Present | Present | Absent | Included |
| Waiting at pickup | Present | Present | Present | Absent | Included |
| Rider home | Present | Absent | Absent | Absent | Singleton excluded |
| Rider navigation drawer | Present | Absent | Absent | Absent | Singleton excluded |
| Ride history empty | Present | Present | Present | Absent | Included |
| Driver activity and ratings | Absent | Present | Present | Absent | Included |
| Add phone number | Present | Absent | Absent | Absent | Singleton excluded |
| Change email | Present | Absent | Absent | Absent | Singleton excluded |
| Contact information | Present | Absent | Absent | Absent | Singleton excluded |
| Personal information | Present | Absent | Absent | Absent | Singleton excluded |
| Profile and Logout | Present | Present | Present | Absent | Included |
| Profile verification required | Present | Present | Present | Absent | Included |
| Emergency contacts | Present | Absent | Absent | Absent | Singleton excluded |
| Driving preferences | Present | Present | Present | Absent | Included |
| Edit driving preferences | Absent | Present | Present | Absent | Included |
| Safety and security | Present | Absent | Absent | Absent | Singleton excluded |
| Invite riders to group | Absent | Present | Present | Absent | Included |
| Regular groups | Absent | Absent | Absent | Present | Singleton excluded |
| Upcoming rides placeholder | Absent | Absent | Absent | Present | Singleton excluded |

## Pictures removed by the singleton rule

| Technology | Caption | Source reference |
|---|---|---|
| Flutter | Password mismatch | Flutter.docx screen 8 |
| Flutter | Gender selection | Flutter.docx screen 10 |
| Flutter | Rider home | Flutter.docx screen 13 |
| Flutter | Rider navigation drawer | Flutter.docx screen 14 |
| Flutter | Vehicle document checklist | Flutter.docx screen 21 |
| Flutter | Safety and security | Flutter.docx screen 24 |
| Flutter | Photo source selection | Flutter.docx screen 27 |
| Flutter | Camera capture | Flutter.docx screen 28 |
| Flutter | Expiry date calendar | Flutter.docx screen 30 |
| Flutter | Expiry date entry | Flutter.docx screen 31 |
| Flutter | Vehicle photos selected | Flutter.docx screen 34 |
| Flutter | Authority and capacity dialog | Flutter.docx screen 35 |
| Flutter | Vehicle registration upload | Flutter.docx screen 40 |
| Flutter | Road route error | Flutter.docx screen 41 |
| Flutter | Personal information | Flutter.docx screen 43 |
| Flutter | Change email | Flutter.docx screen 44 |
| Flutter | Add phone number | Flutter.docx screen 45 |
| Flutter | Contact information | Flutter.docx screen 46 |
| Flutter | Emergency contacts | Flutter.docx screen 47 |
| Flutter | My Vehicles registered | Flutter.docx screen 48 |
| Flutter | Vehicle photos dialog | Flutter.docx screen 50 |
| Flutter | Vehicle image preview | Flutter.docx screen 51 |
| Flutter | Registration preview | Flutter.docx screen 52 |
| Flutter | Published ride details | Flutter.docx screen 54 |
| Flutter | Fare approval error | Flutter.docx screen 56 |
| Next.js | Upcoming rides placeholder | Next.js folder / WhatsApp Image 2026-11-23 at 12.29.40 PM.jpeg |
| Next.js | Regular groups | Next.js folder / WhatsApp Image 2026-11-23 at 12.29.41 PM.jpeg |
| Next.js | Request accepted dialog | Next.js folder / WhatsApp Image 2026-11-23 at 12.29.42 PM (1).jpeg |
| Next.js | Forgot password email | Next.js folder / WhatsApp Image 2026-11-23 at 12.29.51 PM (1).jpeg |
| Next.js | Forgot password phone | Next.js folder / WhatsApp Image 2026-11-23 at 12.29.51 PM.jpeg |

## Included screenshot inventory

| Technology | Screen name | Final slide | Original picture reference |
|---|---|---|---|
| Flutter | Splash | 3 | Flutter.docx screen 1 |
| Flutter | Phone login | 3 | Flutter.docx screen 2 |
| Flutter | Email login | 3 | Flutter.docx screen 3 |
| Flutter | Create account | 4 | Flutter.docx screen 4 |
| Flutter | Email signup | 4 | Flutter.docx screen 6 |
| Flutter | Phone signup | 4 | Flutter.docx screen 5 |
| Flutter | Password creation | 5 | Flutter.docx screen 7 |
| Flutter | Profile setup | 5 | Flutter.docx screen 9 |
| Flutter | Emergency contact form | 5 | Flutter.docx screen 11 |
| Flutter | Choose mode | 6 | Flutter.docx screen 12 |
| Flutter | Verification required dialog | 6 | Flutter.docx screen 25 |
| Flutter | Identity verification | 6 | Flutter.docx screen 26 |
| Flutter | License verification | 7 | Flutter.docx screen 29 |
| Flutter | Vehicle verification | 7 | Flutter.docx screen 32 |
| Flutter | Registration document selected | 7 | Flutter.docx screen 33 |
| Flutter | Verification complete | 8 | Flutter.docx screen 36 |
| Flutter | Verification incomplete | 8 | Flutter.docx screen 18 |
| Flutter | Identity and license checklist | 8 | Flutter.docx screen 19 |
| Flutter | CNIC photo upload | 9 | Flutter.docx screen 37 |
| Flutter | Driver home and map | 9 | Flutter.docx screen 15 |
| Flutter | Driver navigation drawer | 9 | Flutter.docx screen 16 |
| Flutter | Route and stopovers | 10 | Flutter.docx screen 42 |
| Flutter | My Vehicles empty | 10 | Flutter.docx screen 20 |
| Flutter | Vehicle photos | 10 | Flutter.docx screen 39 |
| Flutter | Vehicle details | 11 | Flutter.docx screen 49 |
| Flutter | Ride published | 11 | Flutter.docx screen 53 |
| Flutter | Requests awaiting fare | 11 | Flutter.docx screen 55 |
| Flutter | Navigate to pickup | 12 | Flutter.docx screen 57 |
| Flutter | Waiting at pickup | 12 | Flutter.docx screen 58 |
| Flutter | Rider onboard | 12 | Flutter.docx screen 59 |
| Flutter | Active Driver journey | 13 | Flutter.docx screen 60 |
| Flutter | Ride history empty | 13 | Flutter.docx screen 23 |
| Flutter | Profile verification required | 13 | Flutter.docx screen 17 |
| Flutter | Profile and Logout | 14 | Flutter.docx screen 38 |
| Flutter | Driving preferences | 14 | Flutter.docx screen 22 |
| React Native | Email login | 15 | reactnative.pptx slide 1 |
| React Native | Phone login | 15 | reactnative.pptx slide 1 |
| React Native | Create account | 15 | reactnative.pptx slide 1 |
| React Native | Email signup | 16 | reactnative.pptx slide 2 |
| React Native | Phone signup | 16 | reactnative.pptx slide 2 |
| React Native | Password creation | 16 | reactnative.pptx slide 3 |
| React Native | Profile setup | 17 | reactnative.pptx slide 3 |
| React Native | Emergency contact form | 17 | reactnative.pptx slide 3 |
| React Native | Choose mode | 17 | reactnative.pptx slide 4 |
| React Native | Verification eligibility | 18 | reactnative.pptx slide 4 |
| React Native | Identity verification | 18 | reactnative.pptx slide 4 |
| React Native | License verification | 18 | reactnative.pptx slide 5 |
| React Native | Vehicle verification | 19 | reactnative.pptx slide 5 |
| React Native | Vehicle documents and photos | 19 | reactnative.pptx slide 5 |
| React Native | Verification status | 19 | reactnative.pptx slide 14 |
| React Native | Documents and licenses | 20 | reactnative.pptx slide 14 |
| React Native | Document details | 20 | reactnative.pptx slide 14 |
| React Native | Upload document | 20 | reactnative.pptx slide 15 |
| React Native | Protected document preview | 21 | reactnative.pptx slide 15 |
| React Native | Driver home and map | 21 | reactnative.pptx slide 6 |
| React Native | Driver navigation drawer | 21 | reactnative.pptx slide 13 |
| React Native | Route and stopovers | 22 | reactnative.pptx slide 6 |
| React Native | Choose vehicle | 22 | reactnative.pptx slide 6 |
| React Native | Seats and luggage | 22 | reactnative.pptx slide 9 |
| React Native | My Vehicles | 23 | reactnative.pptx slide 15 |
| React Native | Vehicle details | 23 | reactnative.pptx slide 16 |
| React Native | Add vehicle | 23 | reactnative.pptx slide 16 |
| React Native | Edit vehicle | 24 | reactnative.pptx slide 16 |
| React Native | Vehicle photos | 24 | reactnative.pptx slide 17 |
| React Native | Ride details | 24 | reactnative.pptx slide 7 |
| React Native | Ride preferences | 25 | reactnative.pptx slide 9 |
| React Native | Review and publish | 25 | reactnative.pptx slide 8 |
| React Native | Ride published | 25 | reactnative.pptx slide 7 |
| React Native | Driver My Rides | 26 | reactnative.pptx slide 13 |
| React Native | Incoming requests | 26 | reactnative.pptx slide 7 |
| React Native | Accepted riders | 26 | reactnative.pptx slide 10 |
| React Native | Navigate to pickup | 27 | reactnative.pptx slide 10 |
| React Native | Waiting at pickup | 27 | reactnative.pptx slide 10 |
| React Native | Rider onboard | 27 | reactnative.pptx slide 11 |
| React Native | Active Driver journey | 28 | reactnative.pptx slide 11 |
| React Native | Arrived at drop off | 28 | reactnative.pptx slide 11 |
| React Native | Individual drop off summary | 28 | reactnative.pptx slide 12 |
| React Native | Driver final destination | 29 | reactnative.pptx slide 12 |
| React Native | Ride completed summary | 29 | reactnative.pptx slide 12 |
| React Native | Ride history | 29 | reactnative.pptx slide 18 |
| React Native | Driver activity and ratings | 30 | reactnative.pptx slide 18 |
| React Native | Profile | 30 | reactnative.pptx slide 8 |
| React Native | Profile account options | 30 | reactnative.pptx slide 8 |
| React Native | Driving preferences | 31 | reactnative.pptx slide 17 |
| React Native | Edit driving preferences | 31 | reactnative.pptx slide 17 |
| React Native | Invite riders to group | 31 | reactnative.pptx slide 13 |
| React.js | Splash | 32 | HumRah_ReactJS.pptx slide 1 |
| React.js | Email login | 32 | HumRah_ReactJS.pptx slide 1 |
| React.js | Phone login | 32 | HumRah_ReactJS.pptx slide 1 |
| React.js | Create account | 33 | HumRah_ReactJS.pptx slide 2 |
| React.js | Email signup | 33 | HumRah_ReactJS.pptx slide 2 |
| React.js | Phone signup | 33 | HumRah_ReactJS.pptx slide 2 |
| React.js | Password creation | 34 | HumRah_ReactJS.pptx slide 3 |
| React.js | Profile setup | 34 | HumRah_ReactJS.pptx slide 4 |
| React.js | Emergency contact form | 34 | HumRah_ReactJS.pptx slide 4 |
| React.js | Choose mode | 35 | HumRah_ReactJS.pptx slide 4 |
| React.js | Verification eligibility | 35 | HumRah_ReactJS.pptx slide 5 |
| React.js | Identity verification | 35 | HumRah_ReactJS.pptx slide 5 |
| React.js | License verification | 36 | HumRah_ReactJS.pptx slide 5 |
| React.js | Vehicle verification | 36 | HumRah_ReactJS.pptx slide 6 |
| React.js | Vehicle documents and photos | 36 | HumRah_ReactJS.pptx slide 6 |
| React.js | Verification status | 37 | HumRah_ReactJS.pptx slide 14 |
| React.js | Documents and licenses | 37 | HumRah_ReactJS.pptx slide 14 |
| React.js | Document details | 37 | HumRah_ReactJS.pptx slide 15 |
| React.js | Upload document | 38 | HumRah_ReactJS.pptx slide 15 |
| React.js | Protected document preview | 38 | HumRah_ReactJS.pptx slide 15 |
| React.js | Driver home and map | 38 | HumRah_ReactJS.pptx slide 6 |
| React.js | Driver navigation drawer | 39 | HumRah_ReactJS.pptx slide 13 |
| React.js | Route and stopovers | 39 | HumRah_ReactJS.pptx slide 7 |
| React.js | Choose vehicle | 39 | HumRah_ReactJS.pptx slide 7 |
| React.js | Seats and luggage | 40 | HumRah_ReactJS.pptx slide 7 |
| React.js | My Vehicles | 40 | HumRah_ReactJS.pptx slide 16 |
| React.js | Vehicle details | 40 | HumRah_ReactJS.pptx slide 16 |
| React.js | Add vehicle | 41 | HumRah_ReactJS.pptx slide 16 |
| React.js | Edit vehicle | 41 | HumRah_ReactJS.pptx slide 17 |
| React.js | Vehicle photos | 41 | HumRah_ReactJS.pptx slide 17 |
| React.js | Ride details | 42 | HumRah_ReactJS.pptx slide 8 |
| React.js | Ride preferences | 42 | HumRah_ReactJS.pptx slide 8 |
| React.js | Review and publish | 42 | HumRah_ReactJS.pptx slide 8 |
| React.js | Ride published | 43 | HumRah_ReactJS.pptx slide 9 |
| React.js | Driver My Rides | 43 | HumRah_ReactJS.pptx slide 12 |
| React.js | Incoming requests | 43 | HumRah_ReactJS.pptx slide 9 |
| React.js | Accepted riders | 44 | HumRah_ReactJS.pptx slide 9 |
| React.js | Navigate to pickup | 44 | HumRah_ReactJS.pptx slide 10 |
| React.js | Waiting at pickup | 44 | HumRah_ReactJS.pptx slide 10 |
| React.js | Rider onboard | 45 | HumRah_ReactJS.pptx slide 10 |
| React.js | Active Driver journey | 45 | HumRah_ReactJS.pptx slide 11 |
| React.js | Arrived at drop off | 45 | HumRah_ReactJS.pptx slide 11 |
| React.js | Individual drop off summary | 46 | HumRah_ReactJS.pptx slide 11 |
| React.js | Driver final destination | 46 | HumRah_ReactJS.pptx slide 12 |
| React.js | Ride completed summary | 46 | HumRah_ReactJS.pptx slide 12 |
| React.js | Ride history | 47 | HumRah_ReactJS.pptx slide 18 |
| React.js | Driver activity and ratings | 47 | HumRah_ReactJS.pptx slide 18 |
| React.js | Profile | 47 | HumRah_ReactJS.pptx slide 13 |
| React.js | Profile account options | 48 | HumRah_ReactJS.pptx slide 14 |
| React.js | Driving preferences | 48 | HumRah_ReactJS.pptx slide 17 |
| React.js | Edit driving preferences | 49 | HumRah_ReactJS.pptx slide 18 |
| React.js | Invite riders to group | 49 | HumRah_ReactJS.pptx slide 13 |
| Next.js | Phone login | 50 | Next.js folder / WhatsApp Image 2026-11-23 at 12.29.52 PM (1).jpeg |
| Next.js | Email login | 50 | Next.js folder / WhatsApp Image 2026-11-23 at 12.29.52 PM.jpeg |
| Next.js | Create account | 50 | Next.js folder / WhatsApp Image 2026-11-23 at 12.29.50 PM.jpeg |
| Next.js | Email signup | 51 | Next.js folder / WhatsApp Image 2026-11-23 at 12.29.49 PM (1).jpeg |
| Next.js | Phone signup | 51 | Next.js folder / WhatsApp Image 2026-11-23 at 12.29.49 PM.jpeg |
| Next.js | Password creation | 51 | Next.js folder / WhatsApp Image 2026-11-23 at 12.29.48 PM (1).jpeg |
| Next.js | Choose mode | 52 | Next.js folder / WhatsApp Image 2026-11-23 at 12.29.48 PM.jpeg |
| Next.js | Identity verification | 52 | Next.js folder / WhatsApp Image 2026-11-23 at 12.29.47 PM (1).jpeg |
| Next.js | License verification | 52 | Next.js folder / WhatsApp Image 2026-11-23 at 12.29.47 PM.jpeg |
| Next.js | Vehicle verification | 53 | Next.js folder / WhatsApp Image 2026-11-23 at 12.29.46 PM (1).jpeg |
| Next.js | Verification complete | 53 | Next.js folder / WhatsApp Image 2026-11-23 at 12.29.46 PM.jpeg |
| Next.js | Driver home and map | 53 | Next.js folder / WhatsApp Image 2026-11-23 at 12.29.45 PM (1).jpeg |
| Next.js | Route and stopovers | 54 | Next.js folder / WhatsApp Image 2026-11-23 at 12.29.45 PM.jpeg |
| Next.js | Choose vehicle | 54 | Next.js folder / WhatsApp Image 2026-11-23 at 12.29.44 PM (1).jpeg |
| Next.js | Ride details | 54 | Next.js folder / WhatsApp Image 2026-11-23 at 12.29.44 PM.jpeg |
| Next.js | Review and publish | 55 | Next.js folder / WhatsApp Image 2026-11-23 at 12.29.43 PM (1).jpeg |
| Next.js | Ride published | 55 | Next.js folder / WhatsApp Image 2026-11-23 at 12.29.43 PM.jpeg |
| Next.js | Driver My Rides | 55 | Next.js folder / WhatsApp Image 2026-11-23 at 12.29.41 PM (1).jpeg |
| Next.js | Incoming requests | 56 | Next.js folder / WhatsApp Image 2026-11-23 at 12.29.42 PM (2).jpeg |
| Next.js | Accepted riders | 56 | Next.js folder / WhatsApp Image 2026-11-23 at 12.29.42 PM.jpeg |

## Figma mockup restoration

The following original application slides are copied as editable original slides, preserving their screenshots and layout. Their historical slide numbers may remain inside their content. No screenshot is attributed to a technology merely because it appears in Figma.

| Final slide | Original slide | Original topic |
|---:|---:|---|
| 58 | 3 | Sign-Up: Account Creation Alternative email or phone signup paths |
| 59 | 4 | Profile & Mode Selection Rider profile state before choosing how to use HumRah. |
| 60 | 5 | Login & Account Access Email login, phone login, and password recovery. |
| 61 | 6 | Rider:  Search to Publish Request |
| 62 | 7 | Rider:  Matching Rides to |
| 63 | 8 | Rider→ Driver A rrival |
| 64 | 9 | Rider:  Journey |
| 65 | 10 | Rider: Trip Summary & Rating The rider reviews final contribution and rates the driver. |
| 66 | 11 | Rider: Safety, Sharing & Support Safety tools remain accessible during active rides. |
| 67 | 12 | Mode Switching Allows the concerned  |
| 68 | 13 | Driver Verification: Three-Step Flow Driver verification appears before driver ride-offering flows. |
| 69 | 14 | Driver: Home, Route & Vehicle Setup The driver opens Offer a Ride, confirms route, then selects vehicle seats. |
| 70 | 15 | Driver: Ride Details, Review & Publish Journey cost, visibility and ride preferences are reviewed before publishing. |
| 71 | 16 | Driver: Request Management & Pickup Prep The driver reviews incoming requests and moves toward accepted rider pickup. |
| 72 | 17 | Driver: Confirm Rider Onboard Boarding is confirmed only after the rider has entered the vehicle. |
| 73 | 18 | Driver: Active Ride to Individual Drop-off Individual rider drop-off is not the same as driver journey completion. |
| 74 | 19 | Driver: Final Destination & Completion Receipt After all riders are dropped off, the driver continues to their own destination. |
| 75 | 20 | Driver: Ride Together Again Optional group invitation from the final completed ride screen. |
| 76 | 21 | Average Case: No Match  The rider can adjust preferences or schedule a ride when no current match exists. |
| 77 | 22 | Worst Case: Request Declined or Expired The rider can return to matching rides or modify the search. |
| 78 | 23 | Worst Case: Rider Cancellation Confirmed ride cancellation shows policy impact before completion. |
| 79 | 24 | Safety Exceptions: Report & Emergency SOS Safety reporting and emergency assistance are separated from normal journey flow. |
| 80 | 25 | Driver Exception: Published Ride Cancellation Driver cancellation remains a historical state, not a reactivation flow. |
| 81 | 26 | Groups: Create a Regular Group Regular commute groups support repeat carpool coordination. |
| 82 | 27 | Groups: Invite Contacts The group owner can invite known HumRah contacts. |
| 83 | 28 | Groups: Invitation Response & Membership Recipients accept or decline without automatically reserving seats. |

## Visible notes from Next.js pictures

- Verification completion says no documents were uploaded or verified. This is an explicit frontend demo disclosure.
- Request Accepted says no notification has been sent to a real rider. That screen is a singleton and is omitted from the technology section.
- Upcoming Rides says it is not implemented and is a frontend placeholder. It is also omitted by the singleton rule.
- Some captures are scroll portions rather than complete forms. They remain unmodified and keep their source aspect ratios.
- The complete and cropped password captures are not both included.

## Validation

- PASS: 87 slides and seven native PowerPoint sections, in the documented order.
- PASS: final PPTX opens read-only in native PowerPoint.
- PASS: all 158 selected technology screenshot assets and all 86 Figma mockup assets remain embedded unchanged.
- PASS: technology images retain their aspect ratios and fit within their slide areas.
- PASS: all 26 restored Figma slide renders match the original slide renders pixel for pixel.
- PASS: package integrity, slide geometry, original font policy, three native comparison tables and first-party re-import.
- PASS: visual review of the revised Flutter and Next.js layouts and comparison slides. React.js layouts match the prior reviewed deck except page numbers; the reordered React Native publishing slide also received visual review.
- PASS: the original ERD slide is absent. Source files and the previous final remain preserved.
- NOT RUN: code implementation or live backend testing, outside the picture-only scope.

Final deck: D:/fyp_Humrah/docs/presentations/output/HumRah_Frontend_Comparison_With_NextJS_Figma.pptx