using FeSekty.Permissions;
using Microsoft.AspNetCore.Authorization;

namespace FeSekty.Web.Pages.Reviews;

[Authorize(FeSektyPermissions.Reviews.Default)]
public class IndexModel : FeSektyPageModel
{
    public void OnGet()
    {
    }
}
