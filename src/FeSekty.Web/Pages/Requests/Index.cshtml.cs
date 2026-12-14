using FeSekty.Permissions;
using Microsoft.AspNetCore.Authorization;

namespace FeSekty.Web.Pages.Requests;

[Authorize(FeSektyPermissions.Requests.Default)]
public class IndexModel : FeSektyPageModel
{
    public void OnGet()
    {
    }
}
