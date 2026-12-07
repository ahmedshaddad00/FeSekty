using FeSekty.Localization;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Localization;

namespace FeSekty.Permissions;

public class FeSektyPermissionDefinitionProvider : PermissionDefinitionProvider
{
    public override void Define(IPermissionDefinitionContext context)
    {
        var group = context.AddGroup(FeSektyPermissions.GroupName, L("Permission:FeSekty"));

        group.AddPermission(FeSektyPermissions.Dashboard, L("Permission:Dashboard"));

        var applications = group.AddPermission(FeSektyPermissions.DriverApplications.Default, L("Menu:DriverApplications"));
        applications.AddChild(FeSektyPermissions.DriverApplications.Review, L("Permission:Review"));

        var riders = group.AddPermission(FeSektyPermissions.Riders.Default, L("Menu:Riders"));
        riders.AddChild(FeSektyPermissions.Riders.Manage, L("Permission:Manage"));

        var drivers = group.AddPermission(FeSektyPermissions.Drivers.Default, L("Menu:Drivers"));
        drivers.AddChild(FeSektyPermissions.Drivers.Manage, L("Permission:Manage"));

        var routes = group.AddPermission(FeSektyPermissions.Routes.Default, L("Menu:Routes"));
        routes.AddChild(FeSektyPermissions.Routes.Create, L("Permission:Create"));
        routes.AddChild(FeSektyPermissions.Routes.Edit, L("Permission:Edit"));

        group.AddPermission(FeSektyPermissions.AuditLogs, L("Menu:AuditLog"));
    }

    private static LocalizableString L(string name)
    {
        return LocalizableString.Create<FeSektyResource>(name);
    }
}
