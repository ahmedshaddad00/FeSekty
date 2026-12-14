using System;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace FeSekty.Dashboard;

public interface IReviewAppService : IApplicationService
{
    Task<PagedResultDto<ReviewDto>> GetListAsync(ReviewListInput input);
    Task<ReviewStatsDto> GetStatsAsync();
    Task FlagAsync(Guid id);
    Task UnflagAsync(Guid id);
}
