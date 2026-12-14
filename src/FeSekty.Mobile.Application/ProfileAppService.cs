using System;
using System.Linq;
using System.Threading.Tasks;
using FeSekty.Dashboard;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Identity;
using Volo.Abp.Users;

namespace FeSekty.Mobile;

[Authorize]
public class ProfileAppService : MobileAppService, IProfileAppService
{
    private readonly IdentityUserManager _userManager;
    private readonly IRepository<RiderProfile, Guid> _riders;
    private readonly IRepository<DriverProfile, Guid> _drivers;
    private readonly IRepository<DriverApplication, Guid> _applications;

    public ProfileAppService(
        IdentityUserManager userManager,
        IRepository<RiderProfile, Guid> riders,
        IRepository<DriverProfile, Guid> drivers,
        IRepository<DriverApplication, Guid> applications)
    {
        _userManager = userManager;
        _riders = riders;
        _drivers = drivers;
        _applications = applications;
    }

    public async Task<MobileUserDto> GetMeAsync()
    {
        var user = await _userManager.GetByIdAsync(CurrentUser.GetId());
        var rider = await _riders.FirstOrDefaultAsync(r => r.UserId == user.Id);
        var isDriver = await _drivers.AnyAsync(d => d.UserId == user.Id);
        var application = (await _applications.GetListAsync(a => a.UserId == user.Id))
            .OrderByDescending(a => a.CreationTime).FirstOrDefault();

        return new MobileUserDto
        {
            Id = user.Id,
            UserName = user.UserName,
            Name = user.Name,
            Surname = user.Surname,
            Email = user.Email,
            Phone = user.PhoneNumber,
            UniversityId = rider?.UniversityId,
            UniversityName = rider?.University,
            IsDriver = isDriver,
            DriverStatus = isDriver ? "approved" : application == null ? "none" : Lower(application.Status),
            Roles = CurrentUser.Roles ?? Array.Empty<string>()
        };
    }
}
