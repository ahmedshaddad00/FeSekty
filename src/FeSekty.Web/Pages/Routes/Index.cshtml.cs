using FeSekty.Permissions;
using Microsoft.AspNetCore.Authorization;

namespace FeSekty.Web.Pages.Routes;

[Authorize(FeSektyPermissions.Routes.Default)]
public class IndexModel : FeSektyPageModel
{
    public void OnGet()
    {
    }
}
