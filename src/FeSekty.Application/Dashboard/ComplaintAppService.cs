using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FeSekty.Complaints;
using FeSekty.Permissions;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Identity;
using Volo.Abp.Users;

namespace FeSekty.Dashboard;

[Authorize(FeSektyPermissions.Complaints.Default)]
public class ComplaintAppService : FeSektyAppService, IComplaintAppService
{
    private readonly IRepository<Complaint, Guid> _complaints;
    private readonly IRepository<IdentityUser, Guid> _users;
    private readonly IRepository<DriverProfile, Guid> _drivers;

    public ComplaintAppService(IRepository<Complaint, Guid> complaints, IRepository<IdentityUser, Guid> users,
        IRepository<DriverProfile, Guid> drivers)
    {
        _complaints = complaints;
        _users = users;
        _drivers = drivers;
    }

    public async Task<PagedResultDto<ComplaintDto>> GetListAsync(ComplaintListInput input)
    {
        var query = await CreateQueryAsync();

        if (input.Status.HasValue)
        {
            query = query.Where(x => x.Status == input.Status);
        }

        if (!string.IsNullOrWhiteSpace(input.Filter))
        {
            var f = input.Filter.Trim();
            // "#C-212", "C-212" or "212" also finds the complaint with that number.
            var digits = f.TrimStart('#').TrimStart('C', 'c').TrimStart('-');
            var number = int.TryParse(digits, out var n) ? n : -1;
            query = query.Where(x => x.Number == number || x.Subject.Contains(f) || x.FromName!.Contains(f) || x.AgainstName!.Contains(f));
        }

        var total = await AsyncExecuter.CountAsync(query);
        var items = await AsyncExecuter.ToListAsync(ApplySorting(query, input.Sorting)
            .Skip(input.SkipCount)
            .Take(input.MaxResultCount));

        await FillRolesAsync(items);
        return new PagedResultDto<ComplaintDto>(total, items);
    }

    public async Task<ComplaintDto> GetAsync(Guid id)
    {
        var query = await CreateQueryAsync();
        var item = await AsyncExecuter.FirstOrDefaultAsync(query.Where(x => x.Id == id))
                   ?? throw new EntityNotFoundException(typeof(Complaint), id);
        await FillRolesAsync(new List<ComplaintDto> { item });
        return item;
    }

    public async Task<ComplaintStatsDto> GetStatsAsync()
    {
        var query = await _complaints.GetQueryableAsync();
        var counts = await AsyncExecuter.ToListAsync(query
            .GroupBy(x => x.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() }));

        int Count(ComplaintStatus s) => counts.FirstOrDefault(c => c.Status == s)?.Count ?? 0;

        var now = Clock.Now;
        var monthStart = new DateTime(now.Year, now.Month, 1, 0, 0, 0, now.Kind);
        var lastMonthStart = monthStart.AddMonths(-1);
        var resolvedThisMonth = await AsyncExecuter.CountAsync(query.Where(x =>
            x.Status == ComplaintStatus.Resolved && x.ResolvedAt >= monthStart));
        var resolvedLastMonth = await AsyncExecuter.CountAsync(query.Where(x =>
            x.Status == ComplaintStatus.Resolved && x.ResolvedAt >= lastMonthStart && x.ResolvedAt < monthStart));

        return new ComplaintStatsDto
        {
            ResolvedThisMonth = resolvedThisMonth,
            ResolvedLastMonth = resolvedLastMonth,
            Open = Count(ComplaintStatus.Open),
            InReview = Count(ComplaintStatus.InReview),
            Resolved = Count(ComplaintStatus.Resolved)
        };
    }

    [Authorize(FeSektyPermissions.Complaints.Manage)]
    public async Task StartReviewAsync(Guid id)
    {
        var complaint = await _complaints.GetAsync(id);
        complaint.StartReview();
        await _complaints.UpdateAsync(complaint);
    }

    [Authorize(FeSektyPermissions.Complaints.Manage)]
    public async Task ResolveAsync(Guid id, ResolveComplaintInput input)
    {
        var complaint = await _complaints.GetAsync(id);
        complaint.Resolve(CurrentUser.GetId(), Clock.Now, input.Note);
        await _complaints.UpdateAsync(complaint);
    }

    private static IQueryable<ComplaintDto> ApplySorting(IQueryable<ComplaintDto> query, string? sorting)
    {
        return (sorting ?? string.Empty).Trim().ToLowerInvariant() switch
        {
            "creationtime asc" => query.OrderBy(x => x.CreationTime),
            "priority desc" => query.OrderByDescending(x => x.Priority).ThenByDescending(x => x.CreationTime),
            _ => query
                .OrderByDescending(x => x.IsSos && x.Status != ComplaintStatus.Resolved)
                .ThenByDescending(x => x.CreationTime)
        };
    }

    private async Task FillRolesAsync(List<ComplaintDto> items)
    {
        var ids = items.Select(x => x.FromUserId)
            .Concat(items.Where(x => x.AgainstUserId.HasValue).Select(x => x.AgainstUserId!.Value))
            .Distinct().ToList();
        var drivers = await AsyncExecuter.ToListAsync(
            (await _drivers.GetQueryableAsync()).Where(d => ids.Contains(d.UserId)).Select(d => d.UserId));

        foreach (var item in items)
        {
            item.FromRole = drivers.Contains(item.FromUserId) ? "Driver" : "Rider";
            if (item.AgainstUserId.HasValue)
            {
                item.AgainstRole = drivers.Contains(item.AgainstUserId.Value) ? "Driver" : "Rider";
            }
        }
    }

    private async Task<IQueryable<ComplaintDto>> CreateQueryAsync()
    {
        var complaints = await _complaints.GetQueryableAsync();
        var users = await _users.GetQueryableAsync();

        return from c in complaints
            join u in users on c.FromUserId equals u.Id
            join a in users on c.AgainstUserId equals a.Id into against
            from a in against.DefaultIfEmpty()
            select new ComplaintDto
            {
                Id = c.Id,
                Number = c.Number,
                FromUserId = c.FromUserId,
                FromName = u.Name != null && u.Name != "" ? u.Name + " " + u.Surname : u.UserName,
                AgainstUserId = c.AgainstUserId,
                AgainstName = a == null ? null : a.Name != null && a.Name != "" ? a.Name + " " + a.Surname : a.UserName,
                RideId = c.RideId,
                Subject = c.Subject,
                Description = c.Description,
                Priority = c.Priority,
                Status = c.Status,
                IsSos = c.IsSos,
                ResolvedAt = c.ResolvedAt,
                ResolutionNote = c.ResolutionNote,
                CreationTime = c.CreationTime
            };
    }
}
