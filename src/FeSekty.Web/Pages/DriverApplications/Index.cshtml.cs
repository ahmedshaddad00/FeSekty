using FeSekty.Permissions;
using Microsoft.AspNetCore.Authorization;

namespace FeSekty.Web.Pages.DriverApplications;

[Authorize(FeSektyPermissions.DriverApplications.Default)]
public class IndexModel : FeSektyPageModel
{
    public void OnGet()
    {
    }
}
