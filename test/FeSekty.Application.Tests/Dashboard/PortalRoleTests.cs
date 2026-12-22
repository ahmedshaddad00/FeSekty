using System;
using System.Linq;
using System.Threading.Tasks;
using FeSekty.Permissions;
using Microsoft.AspNetCore.Identity;
using Shouldly;
using Volo.Abp;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Data;
using Volo.Abp.Identity;
using Volo.Abp.Modularity;
using Volo.Abp.PermissionManagement;
using Xunit;
using IdentityUser = Volo.Abp.Identity.IdentityUser;

namespace FeSekty.Dashboard;

public abstract class PortalRoleTests<TStartupModule> : FeSektyApplicationTestBase<TStartupModule>
    where TStartupModule : IAbpModule
{
    private readonly IAdminManagementAppService _admins;
    private readonly IPermissionManager _permissions;
    private readonly IPermissionDefinitionManager _definitions;
    private readonly IdentityUserManager _userManager;
    private readonly IdentityRoleManager _roleManager;
    private readonly PortalRoleDataSeedContributor _seeder;

    protected PortalRoleTests()
    {
        _admins = GetRequiredService<IAdminManagementAppService>();
        _permissions = GetRequiredService<IPermissionManager>();
        _definitions = GetRequiredService<IPermissionDefinitionManager>();
        _userManager = GetRequiredService<IdentityUserManager>();
        _roleManager = GetRequiredService<IdentityRoleManager>();
        _seeder = GetRequiredService<PortalRoleDataSeedContributor>();
    }

    [Fact]
    public async Task Roles_Are_Seeded_With_Their_Permissions()
    {
        foreach (var name in PortalRoles.All)
        {
            (await _roleManager.FindByNameAsync(name)).ShouldNotBeNull().IsStatic.ShouldBeTrue();
        }

        foreach (var name in PortalRoleDataSeedContributor.SupportPermissions)
        {
            (await _definitions.GetOrNullAsync(name)).ShouldNotBeNull(name);
        }

        (await GrantedAsync(PortalRoles.Support))
            .ShouldBe(PortalRoleDataSeedContributor.SupportPermissions, ignoreOrder: true);
        (await GrantedAsync(PortalRoles.Manager)).ShouldBeEmpty();
        (await GrantedAsync(PortalRoles.SuperAdmin)).ShouldContain(FeSektyPermissions.Riders.Manage);
    }

    [Fact]
    public async Task Seeding_Again_Keeps_Permission_Changes()
    {
        await _permissions.SetForRoleAsync(PortalRoles.Support, FeSektyPermissions.Routes.Default, false);
        await _permissions.SetForRoleAsync(PortalRoles.Manager, FeSektyPermissions.Reports, true);

        await _seeder.SeedAsync(new DataSeedContext());

        (await GrantedAsync(PortalRoles.Support)).ShouldNotContain(FeSektyPermissions.Routes.Default);
        (await GrantedAsync(PortalRoles.Manager)).ShouldBe(new[] { FeSektyPermissions.Reports });
    }

    [Fact]
    public async Task Admin_List_Has_Every_Portal_Role_And_Remove_Skips_Super_Admins()
    {
        var before = await _admins.GetStatsAsync();
        var manager = await CreateUserAsync("test.manager", PortalRoles.Manager);
        var support = await CreateUserAsync("test.support", PortalRoles.Support);
        var super = await CreateUserAsync("test.super", PortalRoles.SuperAdmin);

        var stats = await _admins.GetStatsAsync();
        stats.TotalAdmins.ShouldBe(before.TotalAdmins + 3);
        stats.SuperAdmins.ShouldBe(before.SuperAdmins + 1);
        stats.RoleNames.ShouldBe(PortalRoles.All);

        await _admins.RemoveAsync(manager);
        await Should.ThrowAsync<UserFriendlyException>(() => _admins.RemoveAsync(super));

        var ids = (await _admins.GetListAsync(new AdminListInput { MaxResultCount = 100 })).Items.Select(x => x.Id).ToList();
        ids.ShouldNotContain(manager);
        ids.ShouldContain(support);
        ids.ShouldContain(super);
    }

    private async Task<string[]> GrantedAsync(string role) =>
        (await _permissions.GetAllForRoleAsync(role)).Where(p => p.IsGranted).Select(p => p.Name).ToArray();

    private async Task<Guid> CreateUserAsync(string name, string role)
    {
        var id = Guid.NewGuid();
        await WithUnitOfWorkAsync(async () =>
        {
            var user = new IdentityUser(id, name, name + "@test.local");
            (await _userManager.CreateAsync(user)).CheckErrors();
            (await _userManager.AddToRoleAsync(user, role)).CheckErrors();
        });
        return id;
    }
}
