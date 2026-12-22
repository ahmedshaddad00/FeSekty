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

[Authorize(FeSektyPermissions.Drivers.Default)]
public class DriverAppService : FeSektyAppService, IDriverAppService
{
    private readonly IRepository<DriverProfile, Guid> _drivers;
    private readonly IRepository<IdentityUser, Guid> _users;
    private readonly IRepository<Ride, Guid> _rides;
    private readonly IRepository<DriverApplication, Guid> _applications;

    public DriverAppService(
        IRepository<DriverProfile, Guid> drivers,
        IRepository<IdentityUser, Guid> users,
        IRepository<Ride, Guid> rides,
        IRepository<DriverApplication, Guid> applications)
    {
        _drivers = drivers;
        _users = users;
        _rides = rides;
        _applications = applications;
    }

    public async Task<DriverStatsDto> GetStatsAsync()
    {
        var now = Clock.Now;
        var monthStart = new DateTime(now.Year, now.Month, 1);

        var total = await _drivers.CountAsync();
        var newThisMonth = await _drivers.CountAsync(x => x.CreationTime >= monthStart);
        var before = total - newThisMonth;

        return new DriverStatsDto
        {
            Total = total,
            TotalGrowthPercent = before > 0 ? (int)Math.Round(newThisMonth * 100.0 / before) : (newThisMonth > 0 ? 100 : 0),
            OnlineNow = await _drivers.CountAsync(x => x.Availability == DriverAvailability.Online && x.Status == AccountStatus.Active),
            PendingApplications = await _applications.CountAsync(x => x.Status == DriverApplicationStatus.Pending),
            GrantedApplications = await _applications.CountAsync(x => x.Status == DriverApplicationStatus.Approved)
        };
    }

    public async Task<PagedResultDto<DriverDto>> GetListAsync(DriverListInput input)
    {
        if (input.PendingOnly)
        {
            var pending = await GetApplicantsAsync(input.Filter, input.SkipCount, input.MaxResultCount);
            return new PagedResultDto<DriverDto>(pending.Total, pending.Items);
        }

        var query = await CreateQueryAsync();

        if (input.Status.HasValue)
        {
            query = query.Where(x => x.Status == input.Status);
        }

        if (input.Availability.HasValue)
        {
            query = query.Where(x => x.Availability == input.Availability);
        }

        if (!string.IsNullOrWhiteSpace(input.Filter))
        {
            var f = input.Filter.Trim();
            query = query.Where(x =>
                x.Name!.Contains(f) || x.Email!.Contains(f) || x.PlateNumber!.Contains(f) || x.LicenseNumber!.Contains(f));
        }

        var total = await AsyncExecuter.CountAsync(query);
        var items = await AsyncExecuter.ToListAsync(ApplySorting(query, input.Sorting)
            .Skip(input.SkipCount)
            .Take(input.MaxResultCount));

        // Without a status filter, applicants waiting for review follow the drivers.
        if (!input.Status.HasValue && !input.Availability.HasValue)
        {
            var applicants = await GetApplicantsAsync(input.Filter,
                Math.Max(0, input.SkipCount - total), input.MaxResultCount - items.Count);
            items.AddRange(applicants.Items);
            total += applicants.Total;
        }

        return new PagedResultDto<DriverDto>(total, items);
    }

    private async Task<(int Total, List<DriverDto> Items)> GetApplicantsAsync(string? filter, int skip, int take)
    {
        var query = (await _applications.GetQueryableAsync()).Where(x => x.Status == DriverApplicationStatus.Pending);

        if (!string.IsNullOrWhiteSpace(filter))
        {
            var f = filter.Trim();
            query = query.Where(x =>
                x.FullName.Contains(f) || x.UniversityEmail.Contains(f) || x.PlateNumber.Contains(f) || x.LicenseNumber.Contains(f));
        }

        var total = await AsyncExecuter.CountAsync(query);
        if (take <= 0)
        {
            return (total, new List<DriverDto>());
        }

        var items = await AsyncExecuter.ToListAsync(query
            .OrderByDescending(x => x.CreationTime)
            .Skip(skip)
            .Take(take)
            .Select(x => new DriverDto
            {
                Id = x.Id,
                IsApplicant = true,
                Name = x.FullName,
                Email = x.UniversityEmail,
                Phone = x.Phone,
                University = x.University,
                LicenseNumber = x.LicenseNumber,
                VehicleModel = x.VehicleModel,
                PlateNumber = x.PlateNumber,
                Seats = x.Seats,
                CreationTime = x.CreationTime,
                HasLicenseFile = x.LicenseFile != null && x.LicenseFile != "",
                HasCarPhoto = x.CarPhotoFile != null && x.CarPhotoFile != ""
            }));
        return (total, items);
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
    public async Task BlockAsync(Guid id, ReasonInput input)
    {
        var driver = await _drivers.GetAsync(id);
        driver.Block(input.Reason);
        await _drivers.UpdateAsync(driver);
    }

    [Authorize(FeSektyPermissions.Drivers.Manage)]
    public async Task SuspendAsync(Guid id, ReasonInput input)
    {
        var driver = await _drivers.GetAsync(id);
        driver.Suspend(input.Reason);
        await _drivers.UpdateAsync(driver);
    }

    [Authorize(FeSektyPermissions.Drivers.Manage)]
    public async Task ActivateAsync(Guid id)
    {
        var driver = await _drivers.GetAsync(id);
        driver.Activate();
        await _drivers.UpdateAsync(driver);
    }

    private static IQueryable<DriverDto> ApplySorting(IQueryable<DriverDto> query, string? sorting)
    {
        return (sorting ?? string.Empty).Trim().ToLowerInvariant() switch
        {
            "rating desc" => query.OrderByDescending(x => x.Rating ?? -1).ThenByDescending(x => x.Rides),
            "rides desc" => query.OrderByDescending(x => x.Rides).ThenByDescending(x => x.Rating ?? -1),
            "creationtime asc" => query.OrderBy(x => x.CreationTime),
            _ => query.OrderByDescending(x => x.CreationTime)
        };
    }

    private async Task<IQueryable<DriverDto>> CreateQueryAsync()
    {
        var drivers = await _drivers.GetQueryableAsync();
        var users = await _users.GetQueryableAsync();
        var rides = await _rides.GetQueryableAsync();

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
                CreationTime = d.CreationTime,
                Rides = rides.Count(r => r.DriverUserId == d.UserId && r.Status == RideStatus.Completed),
                HasLicenseFile = d.LicenseFile != null && d.LicenseFile != "",
                HasCarPhoto = d.CarPhotoFile != null && d.CarPhotoFile != ""
            };
    }
}
