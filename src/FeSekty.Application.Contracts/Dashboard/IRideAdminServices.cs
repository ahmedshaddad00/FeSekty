using System;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace FeSekty.Dashboard;

public interface IRideAdminAppService : IApplicationService
{
    Task<PagedResultDto<RideAdminDto>> GetListAsync(RideListInput input);
    Task<RideStatsDto> GetStatsAsync();
    Task<RideAdminDto> GetAsync(Guid id);
    Task CancelAsync(Guid id);
}

public interface IRideRequestAppService : IApplicationService
{
    Task<PagedResultDto<RideRequestDto>> GetListAsync(RideRequestListInput input);
    Task<RideRequestStatsDto> GetStatsAsync();
    Task<RideRequestDto> GetAsync(Guid id);
    Task ApproveAsync(Guid id);
    Task RejectAsync(Guid id);
}
