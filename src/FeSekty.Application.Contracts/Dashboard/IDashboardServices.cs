using System;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace FeSekty.Dashboard;

public interface IDashboardAppService : IApplicationService
{
    Task<DashboardSummaryDto> GetSummaryAsync();
    Task<RidesChartDto> GetRidesChartAsync(string? period);
    Task<DashboardHomeDto> GetHomeAsync();
}

public interface IRiderAppService : IApplicationService
{
    Task<PagedResultDto<RiderDto>> GetListAsync(RiderListInput input);
    Task<RiderStatsDto> GetStatsAsync();
    Task<RiderDto> GetAsync(Guid id);
    Task BanAsync(Guid id, ReasonInput input);
    Task BlockAsync(Guid id, ReasonInput input);
    Task SuspendAsync(Guid id, ReasonInput input);
    Task ActivateAsync(Guid id);
}

public interface IDriverAppService : IApplicationService
{
    Task<PagedResultDto<DriverDto>> GetListAsync(DriverListInput input);
    Task<DriverStatsDto> GetStatsAsync();
    Task<DriverDto> GetAsync(Guid id);
    Task BanAsync(Guid id, ReasonInput input);
    Task BlockAsync(Guid id, ReasonInput input);
    Task SuspendAsync(Guid id, ReasonInput input);
    Task ActivateAsync(Guid id);
}

public interface IDriverApplicationAppService : IApplicationService
{
    Task<PagedResultDto<DriverApplicationDto>> GetListAsync(DriverApplicationListInput input);
    Task<DriverApplicationDto> GetAsync(Guid id);
    Task<DriverApplicationDto> CreateAsync(CreateDriverApplicationDto input);
    Task ApproveAsync(Guid id);
    Task RejectAsync(Guid id, ReasonInput input);

    /// <summary>Rejects the application and bans the applicant's account.</summary>
    Task BanAsync(Guid id, ReasonInput input);
}

public interface IRideRouteAppService : IApplicationService
{
    Task<PagedResultDto<RideRouteDto>> GetListAsync(RideRouteListInput input);
    Task<RideRouteDto> GetAsync(Guid id);
    Task<RideRouteDto> CreateAsync(SaveRideRouteDto input);
    Task<RideRouteDto> UpdateAsync(Guid id, SaveRideRouteDto input);
    Task ActivateAsync(Guid id);
    Task DeactivateAsync(Guid id);
    Task<RideRouteStatsDto> GetStatsAsync();
}

public interface IAuditLogAppService : IApplicationService
{
    Task<PagedResultDto<AuditLogItemDto>> GetListAsync(AuditLogListInput input);
}
