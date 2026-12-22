using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Guids;
using Volo.Abp.Identity;
using Volo.Abp.PermissionManagement;
using Volo.Abp.Uow;
using IdentityRole = Volo.Abp.Identity.IdentityRole;

namespace FeSekty.Dashboard;

/// <summary>
/// Creates the Manager and Support roles. Permissions are given only when a role is first created,
/// so later changes made on the Roles page are kept. The super admin role is seeded by the framework.
/// </summary>
public class PortalRoleDataSeedContributor : IDataSeedContributor, ITransientDependency
{
    // Manager starts without permissions: they are decided later, on the Roles page.
    public static readonly IReadOnlyList<string> ManagerPermissions = Array.Empty<string>();

    // Support handles complaints and reviews, and can only look at the rest. The names match FeSektyPermissions.
    public static readonly IReadOnlyList<string> SupportPermissions = new[]
    {
        "FeSekty.Dashboard",
        "FeSekty.Complaints",
        "FeSekty.Complaints.Manage",
        "FeSekty.Reviews",
        "FeSekty.Reviews.Manage",
        "FeSekty.Riders",
        "FeSekty.Drivers",
        "FeSekty.Requests",
        "FeSekty.Rides",
        "FeSekty.Routes"
    };

    private readonly IdentityRoleManager _roleManager;
    private readonly IPermissionDataSeeder _permissionSeeder;
    private readonly IGuidGenerator _guidGenerator;

    public PortalRoleDataSeedContributor(
        IdentityRoleManager roleManager,
        IPermissionDataSeeder permissionSeeder,
        IGuidGenerator guidGenerator)
    {
        _roleManager = roleManager;
        _permissionSeeder = permissionSeeder;
        _guidGenerator = guidGenerator;
    }

    [UnitOfWork]
    public virtual async Task SeedAsync(DataSeedContext context)
    {
        await CreateRoleAsync(PortalRoles.Manager, ManagerPermissions, context.TenantId);
        await CreateRoleAsync(PortalRoles.Support, SupportPermissions, context.TenantId);
    }

    private async Task CreateRoleAsync(string name, IReadOnlyList<string> permissions, Guid? tenantId)
    {
        if (await _roleManager.FindByNameAsync(name) != null)
        {
            return;
        }

        var role = new IdentityRole(_guidGenerator.Create(), name, tenantId) { IsStatic = true, IsPublic = true };
        (await _roleManager.CreateAsync(role)).CheckErrors();
        await _permissionSeeder.SeedAsync(RolePermissionValueProvider.ProviderName, name, permissions, tenantId);
    }
}
