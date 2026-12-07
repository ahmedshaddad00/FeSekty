using System.Threading.Tasks;
using FeSekty.Localization;
using FeSekty.Permissions;
using FeSekty.MultiTenancy;
using Volo.Abp.SettingManagement.Web.Navigation;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Identity.Web.Navigation;
using Volo.Abp.UI.Navigation;
namespace FeSekty.Web.Menus;
public class FeSektyMenuContributor : IMenuContributor
{
    public async Task ConfigureMenuAsync(MenuConfigurationContext context)
    {
        if (context.Menu.Name == StandardMenus.Main)
        {
            await ConfigureMainMenuAsync(context);
        }
    }
    private static Task ConfigureMainMenuAsync(MenuConfigurationContext context)
    {
        var l = context.GetLocalizer<FeSektyResource>();
        //Home
        context.Menu.AddItem(
            new ApplicationMenuItem(
                FeSektyMenus.Home,
                l["Menu:Home"],
                "~/",
                icon: "fa fa-home",
                order: 1
            )
        );
        //Operations
        context.Menu.AddItem(
            new ApplicationMenuItem(FeSektyMenus.Operations, l["Menu:Operations"], icon: "fa fa-car", order: 2)
                .AddItem(new ApplicationMenuItem(FeSektyMenus.DriverApplications, l["Menu:DriverApplications"], "~/DriverApplications")
                    .RequirePermissions(FeSektyPermissions.DriverApplications.Default))
                .AddItem(new ApplicationMenuItem(FeSektyMenus.Riders, l["Menu:Riders"], "~/Riders")
                    .RequirePermissions(FeSektyPermissions.Riders.Default))
                .AddItem(new ApplicationMenuItem(FeSektyMenus.Drivers, l["Menu:Drivers"], "~/Drivers")
                    .RequirePermissions(FeSektyPermissions.Drivers.Default))
                .AddItem(new ApplicationMenuItem(FeSektyMenus.Routes, l["Menu:Routes"], "~/Routes")
                    .RequirePermissions(FeSektyPermissions.Routes.Default))
        );
        //Administration
        var administration = context.Menu.GetAdministration();
        administration.Order = 6;
        //Administration->Identity
        administration.SetSubItemOrder(IdentityMenuNames.GroupName, 1);

        administration.SetSubItemOrder(SettingManagementMenuNames.GroupName, 3);
        //Administration->Settings
        administration.SetSubItemOrder(SettingManagementMenuNames.GroupName, 8);

        administration.AddItem(
            new ApplicationMenuItem(FeSektyMenus.AuditLogs, l["Menu:AuditLog"], "~/AuditLogs", icon: "fa fa-list", order: 7)
                .RequirePermissions(FeSektyPermissions.AuditLogs));

        return Task.CompletedTask;
    }
}
