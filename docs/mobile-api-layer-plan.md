# Mobile API layer – plan (2026-12-14)

Source app: Flutter repo `kjomana05-oss/fe_sekty` (last commit `1b18628`, 2026-12-14), cloned to
`OneDrive/FeSekty/Mobile app/fe_sekty`. (Note: `FeSekty/mobile src` is the React dashboard repo
`FE_SEKTY_FULL_APP`, not the Flutter app.)

## 1. What the Flutter app needs today

| Flutter code | Call it makes / expects | Today |
|---|---|---|
| `ApiManager.getUniversities` | `GET /universities` → `{status, universities:[{id,name,code}]}` | mock |
| `AuthRepository.register` | `POST /auth/register` `{firstName,lastName,phone,email,password}` | mock |
| `AuthRepository.signIn` | `POST /auth/sign-in` (token) | mock |
| `AuthRepository.sendResetCode` | `POST /auth/password/forgot` | mock |
| `AuthRepository.verifyResetCode` | `POST /auth/password/verify-code` (5-digit code) | mock |
| `AuthRepository.resetPassword` | `POST /auth/password/reset` | mock |
| `ApiManager.getRides` | `GET /rides?origin=&destination=` → `{status, originArea, destinationUniversity, rides:[Ride]}` (camelCase) | mock |
| `ApiManager.requestToJoinRide` | `POST /rides/{id}/join`, error text in `message` | mock |
| `RideRepository.publishRide` | `POST /rides` `{pickup_point, destination, seats, days:[{date,pickup_time}], pickup_location?, destination_location?}` (snake_case) | mock |
| `CarSetupRepository.uploadFile` | multipart upload → file reference | mock |
| `CarSetupRepository.saveCarDetails` / `isCarSetupCompleted` | `{car_model, license_file, car_photo_file}` | in memory |
| `UserSession` | token + current user / university | email only, in memory |

`baseUrl` is `YOUR_MOCK_BASE_URL` and `Uri.https(...)` is used, so the app cannot reach a local HTTP backend.

## 2. Decisions (confirmed with the user, 2026-12-14)

1. **Separate layer**: new projects `FeSekty.Mobile.Application.Contracts`, `FeSekty.Mobile.Application`,
   `FeSekty.Mobile.HttpApi` (explicit controllers, route prefix `api/mobile/v1`), hosted by `FeSekty.Web`.
   Domain entities stay in `FeSekty.Domain` and are shared with the admin dashboard.
2. **Sign-up**: email domain must belong to an active `University`; account active at once. Sign-up OTP later
   (the app has no screen for it yet).
3. **Drivers**: car setup creates a pending `DriverApplication` (visible in the dashboard). Publishing a ride
   fails with a clear message until an admin approves it.
4. **Flutter changes**: local branch `feature/backend-integration` + exported `.patch`; nothing pushed.

## 3. Backend design

### 3.1 Projects
| Project | Depends on | Contains |
|---|---|---|
| `FeSekty.Mobile.Application.Contracts` | `FeSekty.Domain.Shared` | DTOs (JSON names match Flutter), service interfaces |
| `FeSekty.Mobile.Application` | Contracts, `FeSekty.Domain` | app services: System, Auth, PasswordReset, Profile, Universities, Rides, Driver/Car, Files |
| `FeSekty.Mobile.HttpApi` | Contracts | controllers under `/api/mobile/v1`, bearer-only (`OpenIddict.Validation.AspNetCore`) |

The old `FeSekty.Application/Mobile` folder and its conventional-controller registration are removed; routes
`/system/ping`, `/auth/register`, `/profile/me` keep their paths.

### 3.2 Domain (new, in `FeSekty.Domain`)
- `University`: `Name`, `Code`, `EmailDomain` (`cu.edu.eg`; subdomains such as `std.eng.asu.edu.eg` match),
  `IsActive`. Seeded with Cairo, Ain Shams, Al-Azhar, Helwan, GUC, BUE, AUC, Shorouk Academy.
- `Ride` (aggregate): driver user, university, pickup point/destination text + optional coordinates, seats,
  seats taken, total trip cost, currency, status (Active/Cancelled), owned `RideDay` rows (date + pickup time).
- `RideJoinRequest`: ride, rider, status (Pending/Accepted/Rejected/Cancelled). Accept takes a seat.
- `DriverApplication` / `DriverProfile`: add `LicenseFile`, `CarPhotoFile`.
- `RiderProfile.UniversityId`.
- Password reset codes: distributed cache (hashed 5-digit code, 10 min expiry, 5 attempts), no table.

### 3.3 Endpoints (`/api/mobile/v1`)
| Method + path | Auth | Notes |
|---|---|---|
| `GET system/ping` | anonymous | health |
| `GET universities` | anonymous | Flutter envelope |
| `POST auth/register` | anonymous | domain check, user name = email, role `AppUser`, `RiderProfile` |
| `POST /connect/token` | anonymous | sign-in (`grant_type=password`, client `FeSekty_Mobile`) and refresh |
| `POST auth/password/forgot` | anonymous | always 200 (no account enumeration); code e-mailed, logged in Development |
| `POST auth/password/verify-code` | anonymous | 400 on wrong/expired code |
| `POST auth/password/reset` | anonymous | uses Identity reset token |
| `GET profile/me` | bearer | + university, phone, driver status |
| `POST files` | bearer | multipart `file`, images/PDF ≤ 5 MB, stored under `App_Data/mobile-uploads` |
| `GET driver/car` / `POST driver/car` | bearer | car setup ↔ `DriverApplication` |
| `GET rides` | bearer | active rides with free seats and an upcoming day, same university, not own; `origin` filters pickup text |
| `POST rides` | bearer, approved driver | publish |
| `GET rides/mine` | bearer | driver's rides |
| `POST rides/{id}/join` | bearer | pending request |
| `GET rides/{id}/join-requests` | bearer, ride owner | |
| `POST join-requests/{id}/accept` / `reject` | bearer, ride owner | accept updates seats |

Errors use the ABP format `{error:{code,message}}`; the Flutter client reads `error.message`.

Cost: no fare model exists yet (BRD "fair split" is open). `Mobile:Rides:DefaultTotalTripCost` (default 200 EGP)
is a placeholder; `yourShare = ceil(total / (driver + accepted riders + you))`.

## 4. Flutter changes
- `ApiConstants.baseUrl` from `--dart-define=API_BASE_URL` (default `http://10.0.2.2:5000/api/mobile/v1`),
  `Uri.parse` instead of `Uri.https`; token endpoint derived from the same host.
- `ApiClient`: bearer header from `UserSession`, ABP error parsing, timeout.
- HTTP implementations of `AuthRepository`, `RideRepository`, `CarSetupRepository`, selected when
  `USE_MOCK_API=false` (mock stays the default).
- Android debug manifest: `INTERNET` + cleartext for `10.0.2.2`.

## 5. Test plan
1. `dotnet build`, EF migration `AddMobileRides`, DbMigrator (seeds universities).
2. Scripted API test (curl): register rider + driver, token, car upload, admin approves, publish ride,
   rider lists rides, joins, driver accepts, password reset with logged code.
3. Emulator: `flutter run --dart-define=USE_MOCK_API=false` against `http://10.0.2.2:5000`; sign up, sign in,
   rides near you, join, car setup, create ride.

## 6. Later (not in this step)
Sign-up OTP, university/domain management pages (Super Admin), matching/ranking by distance, ratings, SOS and
share-trip link, reports, ban enforcement at sign-in/API, fair cost split, secure token storage in the app,
push notifications.
