using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;
using IdentityRole = Volo.Abp.Identity.IdentityRole;
using IdentityRoleManager = Volo.Abp.Identity.IdentityRoleManager;
using IdentityUserManager = Volo.Abp.Identity.IdentityUserManager;

namespace FeSekty.Dashboard;

public class DriverApplicationManager : DomainService
{
    public const string DriverRoleName = "Driver";

    private readonly IRepository<DriverProfile, Guid> _drivers;
    private readonly IdentityUserManager _userManager;
    private readonly IdentityRoleManager _roleManager;

    public DriverApplicationManager(
        IRepository<DriverProfile, Guid> drivers,
        IdentityUserManager userManager,
        IdentityRoleManager roleManager)
    {
        _drivers = drivers;
        _userManager = userManager;
        _roleManager = roleManager;
    }

    public async Task ApproveAsync(DriverApplication application, Guid adminId)
    {
        application.Approve(adminId, Clock.Now);

        if (await _drivers.AnyAsync(d => d.UserId == application.UserId))
        {
            throw new BusinessException(FeSektyDomainErrorCodes.DriverAlreadyExists);
        }

        await _drivers.InsertAsync(new DriverProfile(GuidGenerator.Create(), application.UserId)
        {
            University = application.University,
            Phone = application.Phone,
            LicenseNumber = application.LicenseNumber,
            VehicleModel = application.VehicleModel,
            PlateNumber = application.PlateNumber,
            Seats = application.Seats,
            LicenseFile = application.LicenseFile,
            CarPhotoFile = application.CarPhotoFile
        });

        var user = await _userManager.GetByIdAsync(application.UserId);

        if (await _roleManager.FindByNameAsync(DriverRoleName) == null)
        {
            var role = new IdentityRole(GuidGenerator.Create(), DriverRoleName, CurrentTenant.Id)
            {
                IsPublic = true
            };
            Ensure(await _roleManager.CreateAsync(role));
        }

        if (!await _userManager.IsInRoleAsync(user, DriverRoleName))
        {
            Ensure(await _userManager.AddToRoleAsync(user, DriverRoleName));
        }
    }

    private static void Ensure(IdentityResult result)
    {
        if (!result.Succeeded)
        {
            throw new UserFriendlyException(string.Join(" ", result.Errors.Select(e => e.Description)));
        }
    }
}
