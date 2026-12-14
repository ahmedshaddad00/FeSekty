using System;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace FeSekty.Dashboard;

public interface IUniversityAdminAppService : IApplicationService
{
    Task<PagedResultDto<UniversityDto>> GetListAsync(UniversityListInput input);
    Task<UniversityDto> GetAsync(Guid id);
    Task<UniversityDto> CreateAsync(CreateUniversityDto input);
    Task<UniversityDto> UpdateAsync(Guid id, UpdateUniversityDto input);
    Task ActivateAsync(Guid id);
    Task DeactivateAsync(Guid id);
}
