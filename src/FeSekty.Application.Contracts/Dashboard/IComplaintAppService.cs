using System;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace FeSekty.Dashboard;

public interface IComplaintAppService : IApplicationService
{
    Task<PagedResultDto<ComplaintDto>> GetListAsync(ComplaintListInput input);
    Task<ComplaintDto> GetAsync(Guid id);
    Task<ComplaintStatsDto> GetStatsAsync();
    Task StartReviewAsync(Guid id);
    Task ResolveAsync(Guid id, ResolveComplaintInput input);
}
