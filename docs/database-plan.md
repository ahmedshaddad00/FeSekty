# FeSekty database plan (admin portal + mobile app)

Database: SQL Server `FeSekty`. Table prefix `App`. All aggregates are `FullAuditedAggregateRoot<Guid>` (soft delete, creator, times).
Users, roles, permissions, audit logs: ABP tables (`AbpUsers`, `AbpRoles`, `AbpAuditLogs`, ...).

## Existing tables (migration `AddDashboardCore`)
| Table | Purpose | Key fields |
|---|---|---|
| AppRiderProfiles | Rider data per user | UserId, UniversityId, University, StudentId, Phone, Location, IdVerification, Status, BanReason |
| AppDriverProfiles | Approved driver per user | UserId, University, Phone, LicenseNumber, VehicleModel, PlateNumber, Seats, files, DocumentsComplete, Rating, Availability, Status, BanReason |
| AppDriverApplications | Request to become driver | UserId, FullName, UniversityEmail, University, Phone, license/vehicle data, Status, ReviewedBy, ReviewedAt, RejectReason |
| AppRideRoutes | Fixed routes | Name, DistanceKm, Status |

## Code present, no migration yet
| Table | Purpose | Key fields |
|---|---|---|
| AppUniversities | Allowed universities and e-mail domains | Name, Code, EmailDomain, IsActive |
| AppRides | Ride offered by a driver | DriverUserId, UniversityId, PickupPoint (+lat/lng), Destination (+lat/lng), Seats, SeatsTaken, TotalTripCost, Currency, Status |
| AppRideDays | Days a ride runs | RideId, Date, PickupTime (unique RideId+Date) |
| AppRideJoinRequests | Rider asks to join a ride | RideId, RiderUserId, Status, DecidedAt |

## New tables / changes in this step
| Change | Details |
|---|---|
| RideStatus | Add `InProgress = 2`, `Completed = 3` (keep 0 Active, 1 Cancelled). Methods `Start()`, `Complete()`. |
| AppRides.RouteId | Optional link to `AppRideRoutes` (Top Routes, rides per route). Index. |
| AppComplaints | FromUserId, AgainstUserId?, RideId?, Subject, Description, Priority (Low/Medium/High), Status (Open/InReview/Resolved), IsSos, ResolvedByUserId?, ResolvedAt?, ResolutionNote |
| AppReviews | RideId, ReviewerUserId, TargetUserId, TargetRole (Driver/Rider), Stars 1-5, Comment, IsFlagged |
| AppNotifications | UserId? (null = all admins), Type (DriverApplication, Complaint, RideCancelled, Review, Route, UserBanned), Title, Message, TargetUrl, IsRead, ReadAt |

## Indexes
- Rides: (UniversityId, Status), DriverUserId, RouteId
- RideJoinRequests: (RideId, Status), RiderUserId
- Complaints: Status, FromUserId
- Reviews: TargetUserId, RideId, Stars
- Notifications: (UserId, IsRead)

## Seed (development only, `DemoDataSeedContributor`)
Demo rides, join requests, complaints, reviews and notifications linked to the existing demo users, so every dashboard shows real rows from the database.
