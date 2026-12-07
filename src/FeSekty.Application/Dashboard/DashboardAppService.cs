using System;
using System.Threading.Tasks;
using FeSekty.Permissions;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp.Domain.Repositories;

namespace FeSekty.Dashboard;

[Authorize(FeSektyPermissions.Dashboard)]
public class DashboardAppService : FeSektyAppService, IDashboardAppService
{
    private readonly IRepository<RiderProfile, Guid> _riders;
    private readonly IRepository<DriverProfile, Guid> _drivers;
    private readonly IRepository<RideRoute, Guid> _routes;
    private readonly IRepository<DriverApplication, Guid> _applications;

    public DashboardAppService(
        IRepository<RiderProfile, Guid> riders,
        IRepository<DriverProfile, Guid> drivers,
        IRepository<RideRoute, Guid> routes,
        IRepository<DriverApplication, Guid> applications)
    {
        _riders = riders;
        _drivers = drivers;
        _routes = routes;
        _applications = applications;
    }

    public async Task<DashboardSummaryDto> GetSummaryAsync()
    {
        return new DashboardSummaryDto
        {
            Riders = await _riders.CountAsync(),
            BannedRiders = await _riders.CountAsync(x => x.Status == AccountStatus.Banned),
            Drivers = await _drivers.CountAsync(),
            ActiveDrivers = await _drivers.CountAsync(x => x.Status == AccountStatus.Active),
            ActiveRoutes = await _routes.CountAsync(x => x.Status == RideRouteStatus.Active),
            PendingApplications = await _applications.CountAsync(x => x.Status == DriverApplicationStatus.Pending)
        };
    }
}
