using FeSekty.Permissions;
using Microsoft.AspNetCore.Authorization;

namespace FeSekty.Web.Pages.AuditLogs;

[Authorize(FeSektyPermissions.AuditLogs)]
public class IndexModel : FeSektyPageModel
{
    public void OnGet()
    {
    }
}
