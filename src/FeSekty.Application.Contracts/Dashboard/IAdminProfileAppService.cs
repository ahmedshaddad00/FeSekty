using System;
using System.Threading.Tasks;
using Volo.Abp.Application.Services;
using Volo.Abp.Content;

namespace FeSekty.Dashboard;

public interface IAdminProfileAppService : IApplicationService
{
    Task<AdminProfileDto> GetMeAsync();

    Task SetActiveAsync(bool isActive);

    Task UploadPhotoAsync(IRemoteStreamContent file);

    Task DeletePhotoAsync();

    Task<IRemoteStreamContent?> GetPhotoAsync(Guid id);

    Task<AdminPreferencesDto> GetPreferencesAsync();

    Task UpdatePreferencesAsync(AdminPreferencesDto input);

    Task SetTwoFactorAsync(bool enabled);
}
