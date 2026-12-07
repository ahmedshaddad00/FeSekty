using System;
using System.Linq;
using System.Threading.Tasks;
using FeSekty.Permissions;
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

    public RiderAppService(IRepository<RiderProfile, Guid> riders, IRepository<IdentityUser, Guid> users)
    {
        _riders = riders;
        _users = users;
    }

    public async Task<PagedResultDto<RiderDto>> GetListAsync(AccountListInput input)
    {
        var query = await CreateQueryAsync();

        if (input.Status.HasValue)
        {
            query = query.Where(x => x.Status == input.Status);
        }

        if (!string.IsNullOrWhiteSpace(input.Filter))
        {
            var f = input.Filter.Trim();
            query = query.Where(x =>
                x.Name!.Contains(f) || x.Email!.Contains(f) || x.Phone!.Contains(f) || x.StudentId!.Contains(f));
        }

        var total = await AsyncExecuter.CountAsync(query);
        var items = await AsyncExecuter.ToListAsync(query
            .OrderByDescending(x => x.CreationTime)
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
    public async Task ActivateAsync(Guid id)
    {
        var rider = await _riders.GetAsync(id);
        rider.Activate();
        await _riders.UpdateAsync(rider);
    }

    private async Task<IQueryable<RiderDto>> CreateQueryAsync()
    {
        var riders = await _riders.GetQueryableAsync();
        var users = await _users.GetQueryableAsync();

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
                CreationTime = r.CreationTime
            };
    }
}
