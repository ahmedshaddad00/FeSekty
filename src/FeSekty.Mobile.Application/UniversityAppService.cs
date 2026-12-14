using System;
using System.Linq;
using System.Threading.Tasks;
using FeSekty.Universities;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp.Domain.Repositories;

namespace FeSekty.Mobile;

[AllowAnonymous]
public class UniversityAppService : MobileAppService, IUniversityAppService
{
    private readonly IRepository<University, Guid> _universities;

    public UniversityAppService(IRepository<University, Guid> universities)
    {
        _universities = universities;
    }

    public async Task<UniversityListResponse> GetListAsync()
    {
        var items = await _universities.GetListAsync(u => u.IsActive);
        return new UniversityListResponse
        {
            Universities = items
                .OrderBy(u => u.Name)
                .Select(u => new UniversityDto { Id = u.Id, Name = u.Name, Code = u.Code })
                .ToList()
        };
    }
}
