using System;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace FeSekty.Dashboard;

public interface IAdminManagementAppService : IApplicationService
{
    Task<PagedResultDto<AdminDto>> GetListAsync(AdminListInput input);

    Task<AdminStatsDto> GetStatsAsync();

    Task RemoveAsync(Guid userId);
}
