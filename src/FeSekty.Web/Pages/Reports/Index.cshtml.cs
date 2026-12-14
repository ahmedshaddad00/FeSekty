using FeSekty.Permissions;
using Microsoft.AspNetCore.Authorization;

namespace FeSekty.Web.Pages.Reports;

[Authorize(FeSektyPermissions.Reports)]
public class IndexModel : FeSektyPageModel
{
    public void OnGet()
    {
    }
}
