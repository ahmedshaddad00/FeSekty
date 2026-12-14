using FeSekty.Permissions;
using Microsoft.AspNetCore.Authorization;

namespace FeSekty.Web.Pages.Settings.Universities;

[Authorize(FeSektyPermissions.Universities.Default)]
public class IndexModel : FeSektyPageModel
{
    public void OnGet()
    {
    }
}
