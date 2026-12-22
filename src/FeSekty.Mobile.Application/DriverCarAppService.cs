using System;
using System.Linq;
using System.Threading.Tasks;
using FeSekty.Dashboard;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Identity;
using Volo.Abp.Users;

namespace FeSekty.Mobile;

/// <summary>"Your car" screen. Saving creates (or updates) a pending driver application for the dashboard.</summary>
[Authorize]
public class DriverCarAppService : MobileAppService, IDriverCarAppService
{
    private readonly IRepository<DriverApplication, Guid> _applications;
    private readonly IRepository<DriverProfile, Guid> _drivers;
    private readonly IRepository<RiderProfile, Guid> _riders;
    private readonly IdentityUserManager _userManager;
    private readonly MobileFileAppService _files;

    public DriverCarAppService(
        IRepository<DriverApplication, Guid> applications,
        IRepository<DriverProfile, Guid> drivers,
        IRepository<RiderProfile, Guid> riders,
        IdentityUserManager userManager,
        MobileFileAppService files)
    {
        _applications = applications;
        _drivers = drivers;
        _riders = riders;
        _userManager = userManager;
        _files = files;
    }

    public async Task<CarDetailsDto> GetAsync()
    {
        var me = CurrentUser.GetId();
        var driver = await _drivers.FirstOrDefaultAsync(d => d.UserId == me);
        if (driver != null)
        {
            return new CarDetailsDto
            {
                CarModel = driver.VehicleModel,
                LicenseFile = driver.LicenseFile,
                CarPhotoFile = driver.CarPhotoFile,
                Status = "approved",
                IsComplete = true
            };
        }

        var application = await LatestApplicationAsync(me);
        return application == null
            ? new CarDetailsDto()
            : new CarDetailsDto
            {
                CarModel = application.VehicleModel,
                LicenseFile = application.LicenseFile,
                CarPhotoFile = application.CarPhotoFile,
                Status = Lower(application.Status),
                RejectReason = application.RejectReason,
                IsComplete = application.Status != DriverApplicationStatus.Rejected
            };
    }

    public async Task<CarDetailsDto> SaveAsync(SaveCarDetailsInput input)
    {
        var me = CurrentUser.GetId();
        if (await _drivers.AnyAsync(d => d.UserId == me))
        {
            throw new UserFriendlyException("Your car is already approved. Contact support to change it.");
        }
        if (!_files.IsOwnFile(input.LicenseFile) || !_files.IsOwnFile(input.CarPhotoFile))
        {
            throw new UserFriendlyException("Upload the license and the car photo again.");
        }

        if (await _riders.AnyAsync(r => r.UserId == me && r.Status != AccountStatus.Active))
        {
            throw new UserFriendlyException("Your account is suspended.");
        }

        var application = await LatestApplicationAsync(me);
        if (application == null || application.Status != DriverApplicationStatus.Pending)
        {
            var user = await _userManager.GetByIdAsync(me);
            var rider = await _riders.FirstOrDefaultAsync(r => r.UserId == me);
            application = new DriverApplication(GuidGenerator.Create(), me)
            {
                FullName = $"{user.Name} {user.Surname}".Trim() is { Length: > 0 } fullName ? fullName : user.UserName,
                UniversityEmail = user.Email,
                University = rider?.University ?? string.Empty,
                Phone = user.PhoneNumber
            };
            Fill(application, input);
            await _applications.InsertAsync(application, autoSave: true);
        }
        else
        {
            Fill(application, input);
            await _applications.UpdateAsync(application, autoSave: true);
        }

        return await GetAsync();
    }

    private static void Fill(DriverApplication application, SaveCarDetailsInput input)
    {
        application.VehicleModel = input.CarModel.Trim();
        application.LicenseFile = input.LicenseFile;
        application.CarPhotoFile = input.CarPhotoFile;
    }

    private async Task<DriverApplication?> LatestApplicationAsync(Guid userId) =>
        (await _applications.GetListAsync(a => a.UserId == userId)).OrderByDescending(a => a.CreationTime).FirstOrDefault();
}
