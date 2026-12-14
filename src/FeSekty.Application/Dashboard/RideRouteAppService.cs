using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FeSekty.Permissions;
using FeSekty.Rides;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Domain.Repositories;

namespace FeSekty.Dashboard;

[Authorize(FeSektyPermissions.Routes.Default)]
public class RideRouteAppService : FeSektyAppService, IRideRouteAppService
{
    private readonly IRepository<RideRoute, Guid> _routes;
    private readonly IRepository<Ride, Guid> _rides;

    public RideRouteAppService(IRepository<RideRoute, Guid> routes, IRepository<Ride, Guid> rides)
    {
        _routes = routes;
        _rides = rides;
    }

    public async Task<PagedResultDto<RideRouteDto>> GetListAsync(RideRouteListInput input)
    {
        var query = await _routes.GetQueryableAsync();

        if (input.Status.HasValue)
        {
            query = query.Where(x => x.Status == input.Status);
        }

        if (!string.IsNullOrWhiteSpace(input.Filter))
        {
            var f = input.Filter.Trim();
            query = query.Where(x => x.Name.Contains(f));
        }

        // Routes are a small reference list: load the filtered set, attach ride/driver counts, then sort and page.
        var routes = await AsyncExecuter.ToListAsync(query);
        var codes = await GetCodesAsync();
        var counts = await GetCountsAsync(routes.Select(x => x.Id).ToList());
        var dtos = routes.Select(r => Map(r, codes, counts)).ToList();

        IEnumerable<RideRouteDto> sorted = (input.Sorting ?? string.Empty).Trim().ToLowerInvariant() switch
        {
            "name" or "name asc" => dtos.OrderBy(x => x.Name),
            "creationtime desc" => dtos.OrderByDescending(x => x.CreationTime),
            "distancekm desc" => dtos.OrderByDescending(x => x.DistanceKm),
            "driverscount desc" => dtos.OrderByDescending(x => x.DriversCount).ThenBy(x => x.Name),
            _ => dtos.OrderByDescending(x => x.RidesCount).ThenBy(x => x.Name)
        };

        return new PagedResultDto<RideRouteDto>(dtos.Count,
            sorted.Skip(input.SkipCount).Take(input.MaxResultCount).ToList());
    }

    public async Task<RideRouteStatsDto> GetStatsAsync()
    {
        var query = await _routes.GetQueryableAsync();
        var now = Clock.Now;
        var monthStart = new DateTime(now.Year, now.Month, 1, 0, 0, 0, now.Kind);
        var lastMonthStart = monthStart.AddMonths(-1);

        return new RideRouteStatsDto
        {
            Total = await AsyncExecuter.CountAsync(query),
            Active = await AsyncExecuter.CountAsync(query.Where(x => x.Status == RideRouteStatus.Active)),
            Inactive = await AsyncExecuter.CountAsync(query.Where(x => x.Status == RideRouteStatus.Inactive)),
            CreatedThisMonth = await AsyncExecuter.CountAsync(query.Where(x => x.CreationTime >= monthStart)),
            CreatedLastMonth = await AsyncExecuter.CountAsync(query.Where(x => x.CreationTime >= lastMonthStart && x.CreationTime < monthStart))
        };
    }

    public async Task<RideRouteDto> GetAsync(Guid id)
    {
        var route = await _routes.GetAsync(id);
        return Map(route, await GetCodesAsync(), await GetCountsAsync(new List<Guid> { id }));
    }

    [Authorize(FeSektyPermissions.Routes.Create)]
    public async Task<RideRouteDto> CreateAsync(SaveRideRouteDto input)
    {
        var route = new RideRoute(GuidGenerator.Create(), input.Name, input.DistanceKm);
        await _routes.InsertAsync(route, autoSave: true);
        return await GetAsync(route.Id);
    }

    [Authorize(FeSektyPermissions.Routes.Edit)]
    public async Task<RideRouteDto> UpdateAsync(Guid id, SaveRideRouteDto input)
    {
        var route = await _routes.GetAsync(id);
        route.SetName(input.Name);
        route.DistanceKm = input.DistanceKm;
        await _routes.UpdateAsync(route, autoSave: true);
        return await GetAsync(route.Id);
    }

    [Authorize(FeSektyPermissions.Routes.Edit)]
    public async Task ActivateAsync(Guid id)
    {
        var route = await _routes.GetAsync(id);
        route.Activate();
        await _routes.UpdateAsync(route);
    }

    [Authorize(FeSektyPermissions.Routes.Edit)]
    public async Task DeactivateAsync(Guid id)
    {
        var route = await _routes.GetAsync(id);
        route.Deactivate();
        await _routes.UpdateAsync(route);
    }

    // "R-01", "R-02"... numbered by creation order so a route keeps its code across pages and filters.
    private async Task<Dictionary<Guid, string>> GetCodesAsync()
    {
        var query = await _routes.GetQueryableAsync();
        var ids = await AsyncExecuter.ToListAsync(query.OrderBy(x => x.CreationTime).ThenBy(x => x.Id).Select(x => x.Id));
        return ids.Select((id, i) => new { id, code = "R-" + (i + 1).ToString("00") }).ToDictionary(x => x.id, x => x.code);
    }

    private async Task<Dictionary<Guid, (int Rides, int Drivers)>> GetCountsAsync(List<Guid> routeIds)
    {
        if (routeIds.Count == 0)
        {
            return new Dictionary<Guid, (int Rides, int Drivers)>();
        }

        var rides = await _rides.GetQueryableAsync();
        var rows = await AsyncExecuter.ToListAsync(rides
            .Where(x => x.RouteId != null && routeIds.Contains(x.RouteId.Value))
            .Select(x => new { RouteId = x.RouteId!.Value, x.DriverUserId }));

        return rows.GroupBy(x => x.RouteId).ToDictionary(
            g => g.Key,
            g => (g.Count(), g.Select(x => x.DriverUserId).Distinct().Count()));
    }

    private static RideRouteDto Map(RideRoute route, Dictionary<Guid, string> codes, Dictionary<Guid, (int Rides, int Drivers)> counts)
    {
        counts.TryGetValue(route.Id, out var c);
        return new RideRouteDto
        {
            Id = route.Id,
            Name = route.Name,
            DistanceKm = route.DistanceKm,
            Status = route.Status,
            Code = codes.TryGetValue(route.Id, out var code) ? code : string.Empty,
            RidesCount = c.Rides,
            DriversCount = c.Drivers,
            CreationTime = route.CreationTime
        };
    }
}
