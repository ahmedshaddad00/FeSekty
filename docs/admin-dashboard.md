# Admin dashboard (phase 1)

Razor Pages inside `FeSekty.Web`. Sign in with an ABP admin account.

| Page | URL | Permission |
|---|---|---|
| Home (statistics) | `/Dashboard` | `FeSekty.Dashboard` |
| Driver applications | `/DriverApplications` | `FeSekty.DriverApplications` (`.Review`) |
| Riders | `/Riders` | `FeSekty.Riders` (`.Manage`) |
| Drivers | `/Drivers` | `FeSekty.Drivers` (`.Manage`) |
| Routes | `/Routes` | `FeSekty.Routes` (`.Create`, `.Edit`) |
| Audit log | `/AuditLogs` | `FeSekty.AuditLogs` |
| Admin accounts | `/Identity/Users` | ABP Identity |

Code: entities in `src/FeSekty.Domain/Dashboard`, services in `src/FeSekty.Application/Dashboard`
(HTTP API under `/api/app/...`), pages in `src/FeSekty.Web/Pages`, shared script `wwwroot/dashboard-common.js`.

After pulling these changes run `FeSekty.DbMigrator` once. It creates the new tables and grants the
permissions to the `admin` role.

## How data gets in
- Riders: `POST /api/mobile/v1/auth/register` creates a rider profile. Users registered earlier have none.
- Driver applications: `POST /api/app/driver-application` (admin only, from Swagger) until the mobile
  "apply as driver" endpoint exists.
- Approving an application creates the driver profile and adds the `Driver` role.

## Demo data
Adds one pending driver application (user `demo.driver`, which cannot sign in). Development only.
From `src/FeSekty.DbMigrator`, in PowerShell:

```powershell
$env:DemoData__Seed="true"; dotnet run; Remove-Item Env:DemoData__Seed
```

## Limits
- "Ban" only marks the rider or driver profile. It does **not** block sign-in or API access yet.
- University Microsoft 365 sign-in is not implemented yet.
- Not built yet: requests, rides, complaints, reviews, notifications, reports, settings.
