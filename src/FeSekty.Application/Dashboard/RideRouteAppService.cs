using System;
using System.Linq;
using System.Threading.Tasks;
using FeSekty.Permissions;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Domain.Repositories;

namespace FeSekty.Dashboard;

[Authorize(FeSektyPermissions.Routes.Default)]
public class RideRouteAppService : FeSektyAppService, IRideRouteAppService
{
    private readonly IRepository<RideRoute, Guid> _routes;

    public RideRouteAppService(IRepository<RideRoute, Guid> routes)
    {
        _routes = routes;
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

        var total = await AsyncExecuter.CountAsync(query);
        var items = await AsyncExecuter.ToListAsync(query
            .OrderBy(x => x.Name)
            .Skip(input.SkipCount)
            .Take(input.MaxResultCount));

        return new PagedResultDto<RideRouteDto>(total, items.Select(Map).ToList());
    }

    public async Task<RideRouteDto> GetAsync(Guid id)
    {
        return Map(await _routes.GetAsync(id));
    }

    [Authorize(FeSektyPermissions.Routes.Create)]
    public async Task<RideRouteDto> CreateAsync(SaveRideRouteDto input)
    {
        var route = new RideRoute(GuidGenerator.Create(), input.Name, input.DistanceKm);
        await _routes.InsertAsync(route, autoSave: true);
        return Map(route);
    }

    [Authorize(FeSektyPermissions.Routes.Edit)]
    public async Task<RideRouteDto> UpdateAsync(Guid id, SaveRideRouteDto input)
    {
        var route = await _routes.GetAsync(id);
        route.SetName(input.Name);
        route.DistanceKm = input.DistanceKm;
        await _routes.UpdateAsync(route);
        return Map(route);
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

    private static RideRouteDto Map(RideRoute route) => new()
    {
        Id = route.Id,
        Name = route.Name,
        DistanceKm = route.DistanceKm,
        Status = route.Status
    };
}
