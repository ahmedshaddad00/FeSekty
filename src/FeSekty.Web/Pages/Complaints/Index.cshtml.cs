using FeSekty.Permissions;
using Microsoft.AspNetCore.Authorization;

namespace FeSekty.Web.Pages.Complaints;

[Authorize(FeSektyPermissions.Complaints.Default)]
public class IndexModel : FeSektyPageModel
{
    public void OnGet()
    {
    }
}
