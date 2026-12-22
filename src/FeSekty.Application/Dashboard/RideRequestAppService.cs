using System;
using System.Linq;
using System.Threading.Tasks;
using FeSekty.Permissions;
using FeSekty.Rides;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Identity;

namespace FeSekty.Dashboard;

[Authorize(FeSektyPermissions.Requests.Default)]
public class RideRequestAppService : FeSektyAppService, IRideRequestAppService
{
    private readonly IRepository<RideJoinRequest, Guid> _requests;
    private readonly IRepository<Ride, Guid> _rides;
    private readonly IRepository<IdentityUser, Guid> _users;

    public RideRequestAppService(
        IRepository<RideJoinRequest, Guid> requests,
        IRepository<Ride, Guid> rides,
        IRepository<IdentityUser, Guid> users)
    {
        _requests = requests;
        _rides = rides;
        _users = users;
    }

    public async Task<PagedResultDto<RideRequestDto>> GetListAsync(RideRequestListInput input)
    {
        var query = await CreateQueryAsync();

        if (input.Status.HasValue)
        {
            query = query.Where(x => x.Status == input.Status);
        }

        if (input.From.HasValue)
        {
            var from = input.From.Value.Date;
            query = query.Where(x => x.CreationTime >= from);
        }

        if (input.To.HasValue)
        {
            var before = input.To.Value.Date.AddDays(1);
            query = query.Where(x => x.CreationTime < before);
        }

        if (!string.IsNullOrWhiteSpace(input.Filter))
        {
            var f = input.Filter.Trim();
            // "#4587" or "4587" also finds the ride or request with that number.
            var number = int.TryParse(f.TrimStart('#'), out var n) ? n : -1;
            query = query.Where(x => x.Number == number ||
                x.RiderName!.Contains(f) || x.RiderEmail!.Contains(f) || x.DriverName!.Contains(f) ||
                x.PickupPoint.Contains(f) || x.Destination.Contains(f));
        }

        var total = await AsyncExecuter.CountAsync(query);
        var items = await AsyncExecuter.ToListAsync(ApplySorting(query, input.Sorting)
            .Skip(input.SkipCount)
            .Take(input.MaxResultCount));

        return new PagedResultDto<RideRequestDto>(total, items);
    }

    public async Task<RideRequestStatsDto> GetStatsAsync()
    {
        var requests = await _requests.GetQueryableAsync();
        var counts = await AsyncExecuter.ToListAsync(requests
            .GroupBy(x => x.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() }));

        int Count(RideJoinRequestStatus s) => counts.Where(c => c.Status == s).Sum(c => c.Count);

        var total = counts.Sum(c => c.Count);
        var today = Clock.Now.Date;
        var newToday = await AsyncExecuter.CountAsync(requests.Where(x => x.CreationTime >= today));

        return new RideRequestStatsDto
        {
            Total = total,
            TotalGrowthPercent = GrowthMath.Percent(newToday, total - newToday),
            Pending = Count(RideJoinRequestStatus.Pending),
            Accepted = Count(RideJoinRequestStatus.Accepted),
            Rejected = Count(RideJoinRequestStatus.Rejected),
            Cancelled = Count(RideJoinRequestStatus.Cancelled)
        };
    }

    public async Task<RideRequestDto> GetAsync(Guid id)
    {
        var query = await CreateQueryAsync();
        return await AsyncExecuter.FirstOrDefaultAsync(query.Where(x => x.Id == id))
               ?? throw new EntityNotFoundException(typeof(RideJoinRequest), id);
    }

    [Authorize(FeSektyPermissions.Requests.Manage)]
    public async Task ApproveAsync(Guid id)
    {
        var request = await _requests.GetAsync(id);
        var ride = await _rides.GetAsync(request.RideId, includeDetails: false);
        request.Accept(ride, Clock.Now);
        await _rides.UpdateAsync(ride);
        await _requests.UpdateAsync(request);
    }

    [Authorize(FeSektyPermissions.Requests.Manage)]
    public async Task RejectAsync(Guid id)
    {
        var request = await _requests.GetAsync(id);
        request.Reject(Clock.Now);
        await _requests.UpdateAsync(request);
    }

    private static IQueryable<RideRequestDto> ApplySorting(IQueryable<RideRequestDto> query, string? sorting)
    {
        return (sorting ?? string.Empty).Trim().ToLowerInvariant() switch
        {
            "creationtime asc" => query.OrderBy(x => x.CreationTime),
            "ridername" or "ridername asc" => query.OrderBy(x => x.RiderName).ThenByDescending(x => x.CreationTime),
            "drivername" or "drivername asc" => query.OrderBy(x => x.DriverName).ThenByDescending(x => x.CreationTime),
            _ => query.OrderByDescending(x => x.CreationTime)
        };
    }

    private async Task<IQueryable<RideRequestDto>> CreateQueryAsync()
    {
        var requests = await _requests.GetQueryableAsync();
        var rides = await _rides.GetQueryableAsync();
        var users = await _users.GetQueryableAsync();

        return from q in requests
            join r in rides on q.RideId equals r.Id
            join ru in users on q.RiderUserId equals ru.Id into rus
            from ru in rus.DefaultIfEmpty()
            join du in users on r.DriverUserId equals du.Id into dus
            from du in dus.DefaultIfEmpty()
            select new RideRequestDto
            {
                Id = q.Id,
                Number = q.Number,
                RideId = q.RideId,
                RiderUserId = q.RiderUserId,
                RiderName = ru == null ? null : ru.Name != null && ru.Name != "" ? ru.Name + " " + ru.Surname : ru.UserName,
                RiderEmail = ru == null ? null : ru.Email,
                DriverName = du == null ? null : du.Name != null && du.Name != "" ? du.Name + " " + du.Surname : du.UserName,
                PickupPoint = r.PickupPoint,
                Destination = r.Destination,
                Status = q.Status,
                DecidedAt = q.DecidedAt,
                CreationTime = q.CreationTime
            };
    }
}
