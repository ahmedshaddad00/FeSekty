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

[Authorize(FeSektyPermissions.Riders.Default)]
public class RiderAppService : FeSektyAppService, IRiderAppService
{
    private readonly IRepository<RiderProfile, Guid> _riders;
    private readonly IRepository<IdentityUser, Guid> _users;
    private readonly IRepository<RideJoinRequest, Guid> _requests;

    public RiderAppService(
        IRepository<RiderProfile, Guid> riders,
        IRepository<IdentityUser, Guid> users,
        IRepository<RideJoinRequest, Guid> requests)
    {
        _riders = riders;
        _users = users;
        _requests = requests;
    }

    public async Task<RiderStatsDto> GetStatsAsync()
    {
        var now = Clock.Now;
        var today = now.Date;
        var monthStart = new DateTime(now.Year, now.Month, 1);
        var riders = await _riders.GetQueryableAsync();
        var users = await _users.GetQueryableAsync();
        var requests = await _requests.GetQueryableAsync();

        var total = await AsyncExecuter.CountAsync(riders);
        var newThisMonth = await AsyncExecuter.CountAsync(riders.Where(x => x.CreationTime >= monthStart));
        var before = total - newThisMonth;

        var active = await AsyncExecuter.CountAsync(riders.Where(x => x.Status == AccountStatus.Active));
        var newActiveToday = await AsyncExecuter.CountAsync(riders.Where(x => x.Status == AccountStatus.Active && x.CreationTime >= today));

        var signedInToday = from r in riders
            join u in users on r.UserId equals u.Id
            where u.LastSignInTime != null && u.LastSignInTime >= new DateTimeOffset(today)
            select r.UserId;
        var requestedToday = from r in riders
            join q in requests on r.UserId equals q.RiderUserId
            where q.CreationTime >= today
            select r.UserId;

        return new RiderStatsDto
        {
            Total = total,
            TotalGrowthPercent = before > 0 ? (int)Math.Round(newThisMonth * 100.0 / before) : (newThisMonth > 0 ? 100 : 0),
            ActiveToday = await AsyncExecuter.CountAsync(signedInToday.Union(requestedToday).Distinct()),
            Active = active,
            ActiveGrowthPercent = GrowthMath.Percent(newActiveToday, active - newActiveToday),
            Blocked = await AsyncExecuter.CountAsync(riders.Where(x => x.Status == AccountStatus.Blocked)),
            Suspended = await AsyncExecuter.CountAsync(riders.Where(x => x.Status == AccountStatus.Suspended)),
            Banned = await AsyncExecuter.CountAsync(riders.Where(x => x.Status == AccountStatus.Banned)),
            PendingIdVerification = await AsyncExecuter.CountAsync(riders.Where(x => x.IdVerification == IdVerificationStatus.Pending))
        };
    }

    public async Task<PagedResultDto<RiderDto>> GetListAsync(RiderListInput input)
    {
        var query = await CreateQueryAsync();

        if (input.Status.HasValue)
        {
            query = query.Where(x => x.Status == input.Status);
        }

        if (input.IdVerification.HasValue)
        {
            query = query.Where(x => x.IdVerification == input.IdVerification);
        }

        if (!string.IsNullOrWhiteSpace(input.University))
        {
            var university = input.University.Trim();
            query = query.Where(x => x.University!.Contains(university));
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
            query = query.Where(x =>
                x.Name!.Contains(f) || x.Email!.Contains(f) || x.Phone!.Contains(f) || x.StudentId!.Contains(f));
        }

        var total = await AsyncExecuter.CountAsync(query);
        var items = await AsyncExecuter.ToListAsync(ApplySorting(query, input.Sorting)
            .Skip(input.SkipCount)
            .Take(input.MaxResultCount));

        return new PagedResultDto<RiderDto>(total, items);
    }

    public async Task<RiderDto> GetAsync(Guid id)
    {
        var query = await CreateQueryAsync();
        return await AsyncExecuter.FirstOrDefaultAsync(query.Where(x => x.Id == id))
               ?? throw new EntityNotFoundException(typeof(RiderProfile), id);
    }

    [Authorize(FeSektyPermissions.Riders.Manage)]
    public async Task BanAsync(Guid id, ReasonInput input)
    {
        var rider = await _riders.GetAsync(id);
        rider.Ban(input.Reason);
        await _riders.UpdateAsync(rider);
    }

    [Authorize(FeSektyPermissions.Riders.Manage)]
    public async Task BlockAsync(Guid id, ReasonInput input)
    {
        var rider = await _riders.GetAsync(id);
        rider.Block(input.Reason);
        await _riders.UpdateAsync(rider);
    }

    [Authorize(FeSektyPermissions.Riders.Manage)]
    public async Task SuspendAsync(Guid id, ReasonInput input)
    {
        var rider = await _riders.GetAsync(id);
        rider.Suspend(input.Reason);
        await _riders.UpdateAsync(rider);
    }

    [Authorize(FeSektyPermissions.Riders.Manage)]
    public async Task ActivateAsync(Guid id)
    {
        var rider = await _riders.GetAsync(id);
        rider.Activate();
        await _riders.UpdateAsync(rider);
    }

    private static IQueryable<RiderDto> ApplySorting(IQueryable<RiderDto> query, string? sorting)
    {
        return (sorting ?? string.Empty).Trim().ToLowerInvariant() switch
        {
            "creationtime asc" => query.OrderBy(x => x.CreationTime),
            "rides desc" => query.OrderByDescending(x => x.Rides).ThenByDescending(x => x.CreationTime),
            "name asc" => query.OrderBy(x => x.Name),
            _ => query.OrderByDescending(x => x.CreationTime)
        };
    }

    private async Task<IQueryable<RiderDto>> CreateQueryAsync()
    {
        var riders = await _riders.GetQueryableAsync();
        var users = await _users.GetQueryableAsync();
        var requests = await _requests.GetQueryableAsync();

        return from r in riders
            join u in users on r.UserId equals u.Id
            select new RiderDto
            {
                Id = r.Id,
                Name = u.Name != null && u.Name != "" ? u.Name + " " + u.Surname : u.UserName,
                Email = u.Email,
                Phone = r.Phone,
                University = r.University,
                StudentId = r.StudentId,
                Location = r.Location,
                IdVerification = r.IdVerification,
                Status = r.Status,
                BanReason = r.BanReason,
                CreationTime = r.CreationTime,
                Rides = requests.Count(q => q.RiderUserId == r.UserId && q.Status == RideJoinRequestStatus.Accepted)
            };
    }
}
