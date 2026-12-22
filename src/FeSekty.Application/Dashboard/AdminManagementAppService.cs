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
        var roleNames = await GetPortalRolesAsync();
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
                    .Where(n => n != null).Select(n => n!).OrderBy(RoleOrder).ToList(),
                LastActive = lastActive,
                IsActive = await IsActiveAsync(u.Id),
                CreationTime = u.CreationTime
            });
        }

        return new PagedResultDto<AdminDto>(total, items);
    }

    public async Task<AdminStatsDto> GetStatsAsync()
    {
        var roles = await GetPortalRolesAsync();
        var admins = await AsyncExecuter.ToListAsync(await CreateAdminQueryAsync());
        var stats = new AdminStatsDto
        {
            TotalAdmins = admins.Count,
            SuperAdmins = admins.Count(u => u.Roles.Any(r => roles.GetValueOrDefault(r.RoleId) == PortalRoles.SuperAdmin)),
            RoleNames = roles.Values.OrderBy(RoleOrder).ToList(),
            Roles = roles.Count
        };
        foreach (var admin in admins)
        {
            if (await IsActiveAsync(admin.Id))
            {
                stats.ActiveNow++;
            }
        }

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
        var roles = (await _userManager.GetRolesAsync(user)).Intersect(PortalRoles.All).ToList();
        if (roles.Contains(PortalRoles.SuperAdmin))
        {
            throw new UserFriendlyException(L["CannotRemoveSuperAdmin"]);
        }

        if (roles.Count > 0)
        {
            (await _userManager.RemoveFromRolesAsync(user, roles)).CheckErrors();
        }
    }

    private static int RoleOrder(string name) => PortalRoles.All.ToList().IndexOf(name);

    private async Task<IQueryable<IdentityUser>> CreateAdminQueryAsync()
    {
        var roleIds = (await GetPortalRolesAsync()).Keys.ToList();
        var users = await _users.WithDetailsAsync(u => u.Roles);
        return users.Where(u => u.Roles.Any(r => roleIds.Contains(r.RoleId)));
    }

    private async Task<Dictionary<Guid, string>> GetPortalRolesAsync()
    {
        var names = PortalRoles.All.ToList();
        var roles = await _roles.GetQueryableAsync();
        var list = await AsyncExecuter.ToListAsync(roles.Where(r => names.Contains(r.Name)));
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
