using System.Threading.Tasks;
using FeSekty.Dashboard;
using FeSekty.Permissions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FeSekty.Web.Pages;

[Authorize]
public class DashboardModel : FeSektyPageModel
{
    private readonly IDashboardAppService _dashboard;

    public DashboardSummaryDto? Summary { get; private set; }

    public DashboardModel(IDashboardAppService dashboard)
    {
        _dashboard = dashboard;
    }

    public async Task<IActionResult> OnGetAsync()
    {
        if ((await AuthorizationService.AuthorizeAsync(User, FeSektyPermissions.Dashboard)).Succeeded)
        {
            Summary = await _dashboard.GetSummaryAsync();
            return Page();
        }

        // Students and drivers use the mobile app; this portal is for admins.
        return RedirectToPage("/Account/PasswordChanged", new { kind = "app" });
    }
}
