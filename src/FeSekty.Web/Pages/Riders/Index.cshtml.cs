using FeSekty.Permissions;
using Microsoft.AspNetCore.Authorization;

namespace FeSekty.Web.Pages.Riders;

[Authorize(FeSektyPermissions.Riders.Default)]
public class IndexModel : FeSektyPageModel
{
    public void OnGet()
    {
    }
}
