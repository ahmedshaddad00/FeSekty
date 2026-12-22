using System;
using System.Linq;
using System.Linq.Expressions;
using System.Threading.Tasks;
using FeSekty.Permissions;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Identity;
using Volo.Abp.Users;

namespace FeSekty.Dashboard;

[Authorize(FeSektyPermissions.DriverApplications.Default)]
public class DriverApplicationAppService : FeSektyAppService, IDriverApplicationAppService
{
    private static readonly Expression<Func<DriverApplication, DriverApplicationDto>> ToDto = a => new DriverApplicationDto
    {
        Id = a.Id,
        UserId = a.UserId,
        FullName = a.FullName,
        UniversityEmail = a.UniversityEmail,
        University = a.University,
        Phone = a.Phone,
        LicenseNumber = a.LicenseNumber,
        VehicleModel = a.VehicleModel,
        PlateNumber = a.PlateNumber,
        Seats = a.Seats,
        Status = a.Status,
        RejectReason = a.RejectReason,
        CreationTime = a.CreationTime
    };

    private readonly IRepository<DriverApplication, Guid> _applications;
    private readonly IRepository<RiderProfile, Guid> _riders;
    private readonly IdentityUserManager _userManager;
    private readonly DriverApplicationManager _manager;

    public DriverApplicationAppService(
        IRepository<DriverApplication, Guid> applications,
        IRepository<RiderProfile, Guid> riders,
        IdentityUserManager userManager,
        DriverApplicationManager manager)
    {
        _applications = applications;
        _riders = riders;
        _userManager = userManager;
        _manager = manager;
    }

    public async Task<PagedResultDto<DriverApplicationDto>> GetListAsync(DriverApplicationListInput input)
    {
        var query = await _applications.GetQueryableAsync();

        if (input.Status.HasValue)
        {
            query = query.Where(x => x.Status == input.Status);
        }

        if (!string.IsNullOrWhiteSpace(input.Filter))
        {
            var f = input.Filter.Trim();
            query = query.Where(x =>
                x.FullName.Contains(f) || x.UniversityEmail.Contains(f) || x.Phone!.Contains(f));
        }

        var total = await AsyncExecuter.CountAsync(query);
        var ordered = string.Equals(input.Sorting?.Trim(), "creationTime asc", StringComparison.OrdinalIgnoreCase)
            ? query.OrderBy(x => x.CreationTime)
            : query.OrderByDescending(x => x.CreationTime);
        var items = await AsyncExecuter.ToListAsync(ordered
            .Skip(input.SkipCount)
            .Take(input.MaxResultCount)
            .Select(ToDto));

        return new PagedResultDto<DriverApplicationDto>(total, items);
    }

    public async Task<DriverApplicationDto> GetAsync(Guid id)
    {
        return Map(await _applications.GetAsync(id));
    }

    // Admin-side entry point until the mobile "apply as driver" flow exists.
    [Authorize(FeSektyPermissions.DriverApplications.Review)]
    public async Task<DriverApplicationDto> CreateAsync(CreateDriverApplicationDto input)
    {
        await _userManager.GetByIdAsync(input.UserId);

        var application = new DriverApplication(GuidGenerator.Create(), input.UserId)
        {
            FullName = input.FullName,
            UniversityEmail = input.UniversityEmail,
            University = input.University,
            Phone = input.Phone,
            LicenseNumber = input.LicenseNumber,
            VehicleModel = input.VehicleModel,
            PlateNumber = input.PlateNumber,
            Seats = input.Seats
        };

        await _applications.InsertAsync(application, autoSave: true);
        return Map(application);
    }

    [Authorize(FeSektyPermissions.DriverApplications.Review)]
    public async Task ApproveAsync(Guid id)
    {
        var application = await _applications.GetAsync(id);
        await _manager.ApproveAsync(application, CurrentUser.GetId());
        await _applications.UpdateAsync(application);
    }

    [Authorize(FeSektyPermissions.DriverApplications.Review)]
    public async Task RejectAsync(Guid id, ReasonInput input)
    {
        var application = await _applications.GetAsync(id);
        application.Reject(CurrentUser.GetId(), input.Reason, Clock.Now);
        await _applications.UpdateAsync(application);
    }

    [Authorize(FeSektyPermissions.DriverApplications.Review)]
    [Authorize(FeSektyPermissions.Drivers.Manage)]
    public async Task BanAsync(Guid id, ReasonInput input)
    {
        var application = await _applications.GetAsync(id);
        application.Reject(CurrentUser.GetId(), input.Reason, Clock.Now);
        await _applications.UpdateAsync(application);

        var rider = await _riders.FirstOrDefaultAsync(x => x.UserId == application.UserId);
        if (rider != null)
        {
            rider.Ban(input.Reason);
            await _riders.UpdateAsync(rider);
        }
    }

    private static DriverApplicationDto Map(DriverApplication application) => ToDto.Compile()(application);
}
