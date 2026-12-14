using FeSekty.Permissions;
using Microsoft.AspNetCore.Authorization;

namespace FeSekty.Web.Pages.Settings;

[Authorize(FeSektyPermissions.Dashboard)]
public class IndexModel : FeSektyPageModel
{
    public void OnGet()
    {
    }
}
