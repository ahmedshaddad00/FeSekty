using System;
using System.Linq;
using System.Threading.Tasks;
using FeSekty.Permissions;
using FeSekty.Universities;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Domain.Repositories;

namespace FeSekty.Dashboard;

[Authorize(FeSektyPermissions.Universities.Default)]
public class UniversityAdminAppService : FeSektyAppService, IUniversityAdminAppService
{
    private readonly IRepository<University, Guid> _universities;

    public UniversityAdminAppService(IRepository<University, Guid> universities)
    {
        _universities = universities;
    }

    public async Task<PagedResultDto<UniversityDto>> GetListAsync(UniversityListInput input)
    {
        var query = await _universities.GetQueryableAsync();

        if (input.IsActive.HasValue)
        {
            query = query.Where(x => x.IsActive == input.IsActive);
        }

        if (!string.IsNullOrWhiteSpace(input.Filter))
        {
            var f = input.Filter.Trim();
            query = query.Where(x => x.Name.Contains(f) || x.Code.Contains(f) || x.EmailDomain.Contains(f));
        }

        var total = await AsyncExecuter.CountAsync(query);
        var items = await AsyncExecuter.ToListAsync(query
            .OrderBy(x => x.Name)
            .Skip(input.SkipCount)
            .Take(input.MaxResultCount));

        return new PagedResultDto<UniversityDto>(total, items.Select(Map).ToList());
    }

    public async Task<UniversityDto> GetAsync(Guid id)
    {
        return Map(await _universities.GetAsync(id));
    }

    [Authorize(FeSektyPermissions.Universities.Manage)]
    public async Task<UniversityDto> CreateAsync(CreateUniversityDto input)
    {
        var code = input.Code.Trim().ToUpperInvariant();
        if (await _universities.AnyAsync(x => x.Code == code))
        {
            throw new UserFriendlyException(L["UniversityCodeExists", code]);
        }

        var university = new University(GuidGenerator.Create(), input.Name.Trim(), code, input.EmailDomain)
        {
            IsActive = input.IsActive
        };
        await _universities.InsertAsync(university);
        return Map(university);
    }

    [Authorize(FeSektyPermissions.Universities.Manage)]
    public async Task<UniversityDto> UpdateAsync(Guid id, UpdateUniversityDto input)
    {
        var university = await _universities.GetAsync(id);
        university.SetEmailDomain(input.EmailDomain);
        university.IsActive = input.IsActive;
        await _universities.UpdateAsync(university);
        return Map(university);
    }

    [Authorize(FeSektyPermissions.Universities.Manage)]
    public async Task ActivateAsync(Guid id)
    {
        var university = await _universities.GetAsync(id);
        university.IsActive = true;
        await _universities.UpdateAsync(university);
    }

    [Authorize(FeSektyPermissions.Universities.Manage)]
    public async Task DeactivateAsync(Guid id)
    {
        var university = await _universities.GetAsync(id);
        university.IsActive = false;
        await _universities.UpdateAsync(university);
    }

    private static UniversityDto Map(University u) => new()
    {
        Id = u.Id,
        Name = u.Name,
        Code = u.Code,
        EmailDomain = u.EmailDomain,
        IsActive = u.IsActive,
        CreationTime = u.CreationTime
    };
}
