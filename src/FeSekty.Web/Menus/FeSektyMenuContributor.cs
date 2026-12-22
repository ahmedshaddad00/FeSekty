using System.Threading.Tasks;
using FeSekty.Localization;
using FeSekty.Permissions;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Identity;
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

        context.Menu.AddItem(
            new ApplicationMenuItem(FeSektyMenus.Home, l["Menu:Dashboard"], "~/Dashboard", icon: "fi fi-grid", order: 1));

        context.Menu.AddItem(
            new ApplicationMenuItem(FeSektyMenus.Users, l["Menu:Users"], icon: "fi fi-users", order: 2)
                .AddItem(new ApplicationMenuItem(FeSektyMenus.Riders, l["Menu:Riders"], "~/Riders", icon: "fi fi-user")
                    .RequirePermissions(FeSektyPermissions.Riders.Default))
                .AddItem(new ApplicationMenuItem(FeSektyMenus.Drivers, l["Menu:Drivers"], "~/Drivers", icon: "fi fi-car")
                    .RequirePermissions(FeSektyPermissions.Drivers.Default))
                .AddItem(new ApplicationMenuItem(FeSektyMenus.DriverApplications, l["Menu:DriverApplications"], "~/DriverApplications", icon: "fi fi-car")
                    .RequirePermissions(FeSektyPermissions.DriverApplications.Default)));

        context.Menu.AddItem(
            new ApplicationMenuItem(FeSektyMenus.Requests, l["Menu:Requests"], "~/Requests", icon: "fi fi-file", order: 3)
                .RequirePermissions(FeSektyPermissions.Requests.Default));

        context.Menu.AddItem(
            new ApplicationMenuItem(FeSektyMenus.Complaints, l["Menu:Complaints"], "~/Complaints", icon: "fi fi-chat", order: 4)
                .RequirePermissions(FeSektyPermissions.Complaints.Default));

        context.Menu.AddItem(
            new ApplicationMenuItem(FeSektyMenus.Rides, l["Menu:Rides"], "~/Rides", icon: "fi fi-car", order: 5)
                .RequirePermissions(FeSektyPermissions.Rides.Default));

        context.Menu.AddItem(
            new ApplicationMenuItem(FeSektyMenus.Routes, l["Menu:Routes"], "~/Routes", icon: "fi fi-route", order: 6)
                .RequirePermissions(FeSektyPermissions.Routes.Default));

        context.Menu.AddItem(
            new ApplicationMenuItem(FeSektyMenus.Reports, l["Menu:Reports"], "~/Reports", icon: "fi fi-chart", order: 7)
                .RequirePermissions(FeSektyPermissions.Reports));

        context.Menu.AddItem(
            new ApplicationMenuItem(FeSektyMenus.Reviews, l["Menu:Reviews"], "~/Reviews", icon: "fi fi-star", order: 8)
                .RequirePermissions(FeSektyPermissions.Reviews.Default));

        context.Menu.AddItem(
            new ApplicationMenuItem(FeSektyMenus.AdminManagement, l["Menu:AdminManagement"], "~/AdminManagement", icon: "fi fi-shield", order: 9)
                .RequirePermissions(IdentityPermissions.Users.Default));

        context.Menu.AddItem(
            new ApplicationMenuItem(FeSektyMenus.AuditLogs, l["Menu:AuditLog"], "~/AuditLogs", icon: "fi fi-list", order: 10)
                .RequirePermissions(FeSektyPermissions.AuditLogs));

        // Notifications are reached from the top-bar bell, not the sidebar.
        context.Menu.AddItem(
            new ApplicationMenuItem(FeSektyMenus.Settings, l["Menu:Settings"], "~/Settings", icon: "fi fi-gear", order: 12)
                .RequirePermissions(FeSektyPermissions.Dashboard));

        context.Menu.AddItem(
            new ApplicationMenuItem(FeSektyMenus.LogOut, l["LogOut"], "~/Account/Logout", icon: "fi fi-logout", order: 13));

        // ABP administration pages (roles, setting management) stay reachable by URL and from the Settings page,
        // but are not shown in the sidebar.
        context.Menu.TryRemoveMenuItem(DefaultMenuNames.Application.Main.Administration);

        return Task.CompletedTask;
    }
}
