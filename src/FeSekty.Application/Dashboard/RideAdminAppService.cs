using System;
using System.Collections.Generic;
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

[Authorize(FeSektyPermissions.Rides.Default)]
public class RideAdminAppService : FeSektyAppService, IRideAdminAppService
{
    private readonly IRepository<Ride, Guid> _rides;
    private readonly IRepository<IdentityUser, Guid> _users;
    private readonly IRepository<RideJoinRequest, Guid> _requests;

    public RideAdminAppService(IRepository<Ride, Guid> rides, IRepository<IdentityUser, Guid> users,
        IRepository<RideJoinRequest, Guid> requests)
    {
        _rides = rides;
        _users = users;
        _requests = requests;
    }

    public async Task<PagedResultDto<RideAdminDto>> GetListAsync(RideListInput input)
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
                x.DriverName!.Contains(f) || x.DriverEmail!.Contains(f) ||
                x.PickupPoint.Contains(f) || x.Destination.Contains(f));
        }

        var total = await AsyncExecuter.CountAsync(query);
        var items = await AsyncExecuter.ToListAsync(ApplySorting(query, input.Sorting)
            .Skip(input.SkipCount)
            .Take(input.MaxResultCount));

        await FillRidersAsync(items);
        return new PagedResultDto<RideAdminDto>(total, items);
    }

    public async Task<RideStatsDto> GetStatsAsync()
    {
        var rides = await _rides.GetQueryableAsync();
        var counts = await AsyncExecuter.ToListAsync(rides
            .GroupBy(x => x.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() }));

        int Count(RideStatus s) => counts.Where(c => c.Status == s).Sum(c => c.Count);

        var now = Clock.Now;
        var monthStart = new DateTime(now.Year, now.Month, 1, 0, 0, 0, now.Kind);
        var lastMonthStart = monthStart.AddMonths(-1);
        var thisMonth = await AsyncExecuter.CountAsync(rides.Where(x => x.CreationTime >= monthStart));
        var lastMonth = await AsyncExecuter.CountAsync(rides.Where(x => x.CreationTime >= lastMonthStart && x.CreationTime < monthStart));

        return new RideStatsDto
        {
            ThisMonth = thisMonth,
            LastMonth = lastMonth,
            Total = counts.Sum(c => c.Count),
            Active = Count(RideStatus.Active),
            InProgress = Count(RideStatus.InProgress),
            Completed = Count(RideStatus.Completed),
            Cancelled = Count(RideStatus.Cancelled)
        };
    }

    public async Task<RideAdminDto> GetAsync(Guid id)
    {
        var query = await CreateQueryAsync();
        var item = await AsyncExecuter.FirstOrDefaultAsync(query.Where(x => x.Id == id))
                   ?? throw new EntityNotFoundException(typeof(Ride), id);
        await FillRidersAsync(new List<RideAdminDto> { item });
        return item;
    }

    [Authorize(FeSektyPermissions.Rides.Manage)]
    public async Task CancelAsync(Guid id)
    {
        var ride = await _rides.GetAsync(id, includeDetails: false);
        ride.Cancel();
        await _rides.UpdateAsync(ride);
    }

    private static IQueryable<RideAdminDto> ApplySorting(IQueryable<RideAdminDto> query, string? sorting)
    {
        return (sorting ?? string.Empty).Trim().ToLowerInvariant() switch
        {
            "creationtime asc" => query.OrderBy(x => x.CreationTime),
            "firstdate desc" => query.OrderByDescending(x => x.FirstDate).ThenByDescending(x => x.CreationTime),
            "drivername" or "drivername asc" => query.OrderBy(x => x.DriverName).ThenByDescending(x => x.CreationTime),
            _ => query.OrderByDescending(x => x.CreationTime)
        };
    }

    // Names of the riders whose join request was accepted, joined with ", ".
    private async Task FillRidersAsync(List<RideAdminDto> items)
    {
        if (items.Count == 0)
        {
            return;
        }

        var rideIds = items.Select(x => x.Id).ToList();
        var requests = await _requests.GetQueryableAsync();
        var users = await _users.GetQueryableAsync();
        var riders = await AsyncExecuter.ToListAsync(
            from q in requests
            join u in users on q.RiderUserId equals u.Id
            where rideIds.Contains(q.RideId) && q.Status == RideJoinRequestStatus.Accepted
            orderby q.CreationTime
            select new { q.RideId, Name = u.Name != null && u.Name != "" ? u.Name + " " + u.Surname : u.UserName });

        foreach (var item in items)
        {
            var names = riders.Where(r => r.RideId == item.Id).Select(r => r.Name).ToList();
            item.RiderNames = names.Count == 0 ? null : string.Join(", ", names);
        }
    }

    private async Task<IQueryable<RideAdminDto>> CreateQueryAsync()
    {
        var rides = await _rides.GetQueryableAsync();
        var users = await _users.GetQueryableAsync();

        return from r in rides
            join u in users on r.DriverUserId equals u.Id into du
            from u in du.DefaultIfEmpty()
            select new RideAdminDto
            {
                Id = r.Id,
                Number = r.Number,
                DriverUserId = r.DriverUserId,
                DriverName = u == null ? null : u.Name != null && u.Name != "" ? u.Name + " " + u.Surname : u.UserName,
                DriverEmail = u == null ? null : u.Email,
                PickupPoint = r.PickupPoint,
                Destination = r.Destination,
                FirstDate = r.Days.OrderBy(d => d.Date).Select(d => (DateOnly?)d.Date).FirstOrDefault(),
                PickupTime = r.Days.OrderBy(d => d.Date).Select(d => (TimeOnly?)d.PickupTime).FirstOrDefault(),
                DayCount = r.Days.Count,
                Seats = r.Seats,
                SeatsTaken = r.SeatsTaken,
                TotalTripCost = r.TotalTripCost,
                Currency = r.Currency,
                Status = r.Status,
                CreationTime = r.CreationTime
            };
    }
}
