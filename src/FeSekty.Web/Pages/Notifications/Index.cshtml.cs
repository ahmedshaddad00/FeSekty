using FeSekty.Permissions;
using Microsoft.AspNetCore.Authorization;

namespace FeSekty.Web.Pages.Notifications;

[Authorize(FeSektyPermissions.Notifications)]
public class IndexModel : FeSektyPageModel
{
    public void OnGet()
    {
    }
}
