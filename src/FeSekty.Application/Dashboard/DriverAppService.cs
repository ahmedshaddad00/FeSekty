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

[Authorize(FeSektyPermissions.Drivers.Default)]
public class DriverAppService : FeSektyAppService, IDriverAppService
{
    private readonly IRepository<DriverProfile, Guid> _drivers;
    private readonly IRepository<IdentityUser, Guid> _users;

    public DriverAppService(IRepository<DriverProfile, Guid> drivers, IRepository<IdentityUser, Guid> users)
    {
        _drivers = drivers;
        _users = users;
    }

    public async Task<PagedResultDto<DriverDto>> GetListAsync(AccountListInput input)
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
                x.Name!.Contains(f) || x.Email!.Contains(f) || x.PlateNumber!.Contains(f) || x.LicenseNumber!.Contains(f));
        }

        var total = await AsyncExecuter.CountAsync(query);
        var items = await AsyncExecuter.ToListAsync(query
            .OrderByDescending(x => x.CreationTime)
            .Skip(input.SkipCount)
            .Take(input.MaxResultCount));

        return new PagedResultDto<DriverDto>(total, items);
    }

    public async Task<DriverDto> GetAsync(Guid id)
    {
        var query = await CreateQueryAsync();
        return await AsyncExecuter.FirstOrDefaultAsync(query.Where(x => x.Id == id))
               ?? throw new EntityNotFoundException(typeof(DriverProfile), id);
    }

    [Authorize(FeSektyPermissions.Drivers.Manage)]
    public async Task BanAsync(Guid id, ReasonInput input)
    {
        var driver = await _drivers.GetAsync(id);
        driver.Ban(input.Reason);
        await _drivers.UpdateAsync(driver);
    }

    [Authorize(FeSektyPermissions.Drivers.Manage)]
    public async Task ActivateAsync(Guid id)
    {
        var driver = await _drivers.GetAsync(id);
        driver.Activate();
        await _drivers.UpdateAsync(driver);
    }

    private async Task<IQueryable<DriverDto>> CreateQueryAsync()
    {
        var drivers = await _drivers.GetQueryableAsync();
        var users = await _users.GetQueryableAsync();

        return from d in drivers
            join u in users on d.UserId equals u.Id
            select new DriverDto
            {
                Id = d.Id,
                Name = u.Name != null && u.Name != "" ? u.Name + " " + u.Surname : u.UserName,
                Email = u.Email,
                Phone = d.Phone,
                University = d.University,
                LicenseNumber = d.LicenseNumber,
                VehicleModel = d.VehicleModel,
                PlateNumber = d.PlateNumber,
                Seats = d.Seats,
                DocumentsComplete = d.DocumentsComplete,
                Rating = d.Rating,
                Availability = d.Availability,
                Status = d.Status,
                BanReason = d.BanReason,
                CreationTime = d.CreationTime
            };
    }
}
