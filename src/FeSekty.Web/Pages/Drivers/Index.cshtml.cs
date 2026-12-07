using FeSekty.Permissions;
using Microsoft.AspNetCore.Authorization;

namespace FeSekty.Web.Pages.Drivers;

[Authorize(FeSektyPermissions.Drivers.Default)]
public class IndexModel : FeSektyPageModel
{
    public void OnGet()
    {
    }
}
