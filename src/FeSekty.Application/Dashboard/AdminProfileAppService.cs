using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using FeSekty.Permissions;
using FeSekty.Settings;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp;
using Volo.Abp.BlobStoring;
using Volo.Abp.Content;
using Volo.Abp.Identity;
using Volo.Abp.SettingManagement;
using Volo.Abp.Settings;
using Volo.Abp.Users;
using Microsoft.AspNetCore.Identity;

namespace FeSekty.Dashboard;

[BlobContainerName("admin-profile-photos")]
public class AdminProfilePhotoContainer
{
}

[Authorize(FeSektyPermissions.Dashboard)]
public class AdminProfileAppService : FeSektyAppService, IAdminProfileAppService
{
    private const long MaxPhotoBytes = 2 * 1024 * 1024;

    private readonly IdentityUserManager _userManager;
    private readonly ISettingManager _settingManager;
    private readonly IBlobContainer<AdminProfilePhotoContainer> _photos;

    public AdminProfileAppService(
        IdentityUserManager userManager,
        ISettingManager settingManager,
        IBlobContainer<AdminProfilePhotoContainer> photos)
    {
        _userManager = userManager;
        _settingManager = settingManager;
        _photos = photos;
    }

    public async Task<AdminProfileDto> GetMeAsync()
    {
        var user = await GetCurrentUserAsync();
        var name = string.Join(" ", new[] { user.Name, user.Surname }.Where(x => !string.IsNullOrWhiteSpace(x))).Trim();
        if (name.Length == 0)
        {
            name = user.UserName;
        }

        return new AdminProfileDto
        {
            Id = user.Id,
            UserName = user.UserName,
            Email = user.Email,
            Name = name,
            Initials = GetInitials(name),
            HasPhoto = await _photos.ExistsAsync(user.Id.ToString()),
            IsActive = await SettingProvider.GetAsync<bool>(FeSektySettings.Admin.IsActive),
            PasswordChangedDaysAgo = user.LastPasswordChangeTime.HasValue
                ? (int)Math.Max(0, (Clock.Now - user.LastPasswordChangeTime.Value.LocalDateTime).TotalDays)
                : null,
            TwoFactorEnabled = user.TwoFactorEnabled
        };
    }

    public async Task SetActiveAsync(bool isActive)
    {
        await _settingManager.SetForCurrentUserAsync(FeSektySettings.Admin.IsActive, isActive.ToString().ToLowerInvariant(), forceToSet: true);
    }

    public async Task UploadPhotoAsync(IRemoteStreamContent file)
    {
        if (file == null)
        {
            throw new UserFriendlyException(L["PhotoRequired"]);
        }

        var type = (file.ContentType ?? string.Empty).ToLowerInvariant();
        if (type != "image/jpeg" && type != "image/png" && type != "image/jpg")
        {
            throw new UserFriendlyException(L["PhotoInvalidType"]);
        }

        using var buffer = new MemoryStream();
        await file.GetStream().CopyToAsync(buffer);
        if (buffer.Length == 0 || buffer.Length > MaxPhotoBytes)
        {
            throw new UserFriendlyException(L["PhotoTooLarge"]);
        }

        var bytes = buffer.ToArray();
        var isPng = bytes.Length > 4 && bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47;
        var isJpg = bytes.Length > 3 && bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF;
        if (!isPng && !isJpg)
        {
            throw new UserFriendlyException(L["PhotoInvalidType"]);
        }

        await _photos.SaveAsync(CurrentUser.GetId().ToString(), bytes, overrideExisting: true);
    }

    public async Task DeletePhotoAsync()
    {
        await _photos.DeleteAsync(CurrentUser.GetId().ToString());
    }

    public async Task<IRemoteStreamContent?> GetPhotoAsync(Guid id)
    {
        var bytes = await _photos.GetAllBytesOrNullAsync(id.ToString());
        if (bytes == null)
        {
            return null;
        }

        var isPng = bytes.Length > 4 && bytes[0] == 0x89 && bytes[1] == 0x50;
        return new RemoteStreamContent(new MemoryStream(bytes), "photo" + (isPng ? ".png" : ".jpg"), isPng ? "image/png" : "image/jpeg");
    }

    public async Task<AdminPreferencesDto> GetPreferencesAsync()
    {
        return new AdminPreferencesDto
        {
            EmailNotifications = await SettingProvider.GetAsync<bool>(FeSektySettings.Admin.EmailNotifications),
            NewDriverAlerts = await SettingProvider.GetAsync<bool>(FeSektySettings.Admin.NewDriverAlerts),
            ComplaintAlerts = await SettingProvider.GetAsync<bool>(FeSektySettings.Admin.ComplaintAlerts),
            WeeklyReport = await SettingProvider.GetAsync<bool>(FeSektySettings.Admin.WeeklyReport)
        };
    }

    public async Task UpdatePreferencesAsync(AdminPreferencesDto input)
    {
        await SetBoolAsync(FeSektySettings.Admin.EmailNotifications, input.EmailNotifications);
        await SetBoolAsync(FeSektySettings.Admin.NewDriverAlerts, input.NewDriverAlerts);
        await SetBoolAsync(FeSektySettings.Admin.ComplaintAlerts, input.ComplaintAlerts);
        await SetBoolAsync(FeSektySettings.Admin.WeeklyReport, input.WeeklyReport);
    }

    public async Task SetTwoFactorAsync(bool enabled)
    {
        var user = await GetCurrentUserAsync();
        (await _userManager.SetTwoFactorEnabledAsync(user, enabled)).CheckErrors();
    }

    private Task SetBoolAsync(string name, bool value)
    {
        return _settingManager.SetForCurrentUserAsync(name, value.ToString().ToLowerInvariant());
    }

    private async Task<IdentityUser> GetCurrentUserAsync()
    {
        return await _userManager.GetByIdAsync(CurrentUser.GetId());
    }

    private static string GetInitials(string name)
    {
        var parts = name.Split(new[] { ' ', '.', '_', '-' }, StringSplitOptions.RemoveEmptyEntries);
        var initials = parts.Length >= 2
            ? $"{parts[0][0]}{parts[1][0]}"
            : name.Length >= 2 ? name.Substring(0, 2) : name;
        return initials.ToUpperInvariant();
    }
}
