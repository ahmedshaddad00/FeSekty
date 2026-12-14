using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Identity;
using Microsoft.AspNetCore.Identity;
using Volo.Abp.SettingManagement;
using IdentityUser = Volo.Abp.Identity.IdentityUser;
using IdentityRole = Volo.Abp.Identity.IdentityRole;

namespace FeSekty.Dashboard;

[Authorize(IdentityPermissions.Users.Default)]
public class AdminManagementAppService : FeSektyAppService, IAdminManagementAppService
{
    public const string AdminRoleName = "admin";
    public const string IsActiveSettingName = "FeSekty.Admin.IsActive";

    private readonly IRepository<IdentityUser, Guid> _users;
    private readonly IRepository<IdentityRole, Guid> _roles;
    private readonly IRepository<IdentitySecurityLog, Guid> _securityLogs;
    private readonly IdentityUserManager _userManager;
    private readonly ISettingManager _settingManager;

    public AdminManagementAppService(
        IRepository<IdentityUser, Guid> users,
        IRepository<IdentityRole, Guid> roles,
        IRepository<IdentitySecurityLog, Guid> securityLogs,
        IdentityUserManager userManager,
        ISettingManager settingManager)
    {
        _users = users;
        _roles = roles;
        _securityLogs = securityLogs;
        _userManager = userManager;
        _settingManager = settingManager;
    }

    public async Task<PagedResultDto<AdminDto>> GetListAsync(AdminListInput input)
    {
        var query = await CreateAdminQueryAsync();
        if (query == null)
        {
            return new PagedResultDto<AdminDto>(0, new List<AdminDto>());
        }

        if (!string.IsNullOrWhiteSpace(input.Filter))
        {
            var f = input.Filter.Trim();
            query = query.Where(u =>
                u.UserName.Contains(f) || u.Email.Contains(f) ||
                (u.Name != null && u.Name.Contains(f)) || (u.Surname != null && u.Surname.Contains(f)));
        }

        var total = await AsyncExecuter.CountAsync(query);
        var users = await AsyncExecuter.ToListAsync(query
            .OrderBy(u => u.UserName)
            .Skip(input.SkipCount)
            .Take(input.MaxResultCount));

        var ids = users.Select(u => u.Id).ToList();
        var roleNames = await GetRoleNamesAsync(users);
        var lastLogs = await GetLastSecurityLogsAsync(ids);

        var items = new List<AdminDto>();
        foreach (var u in users)
        {
            lastLogs.TryGetValue(u.Id, out var lastLog);
            DateTime? lastActive = lastLog;
            if (u.LastSignInTime.HasValue && (!lastActive.HasValue || u.LastSignInTime.Value.UtcDateTime > lastActive.Value))
            {
                lastActive = u.LastSignInTime.Value.UtcDateTime;
            }

            items.Add(new AdminDto
            {
                Id = u.Id,
                Name = string.IsNullOrWhiteSpace(u.Name) ? u.UserName : (u.Name + " " + u.Surname).Trim(),
                UserName = u.UserName,
                Email = u.Email,
                PhoneNumber = u.PhoneNumber,
                Roles = u.Roles.Select(r => roleNames.TryGetValue(r.RoleId, out var n) ? n : null)
                    .Where(n => n != null).Select(n => n!).OrderBy(n => n).ToList(),
                LastActive = lastActive,
                IsActive = await IsActiveAsync(u.Id),
                CreationTime = u.CreationTime
            });
        }

        return new PagedResultDto<AdminDto>(total, items);
    }

    public async Task<AdminStatsDto> GetStatsAsync()
    {
        var stats = new AdminStatsDto();
        var query = await CreateAdminQueryAsync();
        if (query != null)
        {
            var ids = await AsyncExecuter.ToListAsync(query.Select(u => u.Id));
            stats.TotalAdmins = ids.Count;
            foreach (var id in ids)
            {
                if (await IsActiveAsync(id))
                {
                    stats.ActiveNow++;
                }
            }
        }

        var roles = await _roles.GetQueryableAsync();
        stats.RoleNames = await AsyncExecuter.ToListAsync(roles.OrderBy(r => r.Name).Select(r => r.Name));
        stats.Roles = stats.RoleNames.Count;
        return stats;
    }

    [Authorize(IdentityPermissions.Users.Update)]
    public async Task RemoveAsync(Guid userId)
    {
        if (CurrentUser.Id == userId)
        {
            throw new UserFriendlyException(L["CannotRemoveYourself"]);
        }

        var user = await _userManager.GetByIdAsync(userId);
        var roleName = await FindAdminRoleNameAsync()
                       ?? throw new UserFriendlyException(L["AdminRoleNotFound"]);

        if (!await _userManager.IsInRoleAsync(user, roleName))
        {
            return;
        }

        (await _userManager.RemoveFromRoleAsync(user, roleName)).CheckErrors();
    }

    private async Task<IQueryable<IdentityUser>?> CreateAdminQueryAsync()
    {
        var roleId = await FindAdminRoleIdAsync();
        if (roleId == null)
        {
            return null;
        }

        var users = await _users.WithDetailsAsync(u => u.Roles);
        return users.Where(u => u.Roles.Any(r => r.RoleId == roleId.Value));
    }

    private async Task<Guid?> FindAdminRoleIdAsync()
    {
        var normalized = AdminRoleName.ToUpperInvariant();
        var roles = await _roles.GetQueryableAsync();
        var role = await AsyncExecuter.FirstOrDefaultAsync(roles.Where(r => r.NormalizedName == normalized));
        return role?.Id;
    }

    private async Task<string?> FindAdminRoleNameAsync()
    {
        var normalized = AdminRoleName.ToUpperInvariant();
        var roles = await _roles.GetQueryableAsync();
        var role = await AsyncExecuter.FirstOrDefaultAsync(roles.Where(r => r.NormalizedName == normalized));
        return role?.Name;
    }

    private async Task<Dictionary<Guid, string>> GetRoleNamesAsync(List<IdentityUser> users)
    {
        var roleIds = users.SelectMany(u => u.Roles.Select(r => r.RoleId)).Distinct().ToList();
        if (roleIds.Count == 0)
        {
            return new Dictionary<Guid, string>();
        }

        var roles = await _roles.GetQueryableAsync();
        var list = await AsyncExecuter.ToListAsync(roles.Where(r => roleIds.Contains(r.Id)));
        return list.ToDictionary(r => r.Id, r => r.Name);
    }

    private async Task<Dictionary<Guid, DateTime>> GetLastSecurityLogsAsync(List<Guid> userIds)
    {
        if (userIds.Count == 0)
        {
            return new Dictionary<Guid, DateTime>();
        }

        var logs = await _securityLogs.GetQueryableAsync();
        var rows = await AsyncExecuter.ToListAsync(logs
            .Where(l => l.UserId != null && userIds.Contains(l.UserId.Value))
            .GroupBy(l => l.UserId!.Value)
            .Select(g => new { UserId = g.Key, Last = g.Max(l => l.CreationTime) }));
        return rows.ToDictionary(r => r.UserId, r => r.Last);
    }

    private async Task<bool> IsActiveAsync(Guid userId)
    {
        try
        {
            var value = await _settingManager.GetOrNullForUserAsync(IsActiveSettingName, userId, fallback: true);
            return string.Equals(value, "true", StringComparison.OrdinalIgnoreCase);
        }
        catch (AbpException)
        {
            // The setting is not defined (yet): treat as inactive.
            return false;
        }
    }
}
