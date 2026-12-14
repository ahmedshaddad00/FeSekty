using Microsoft.AspNetCore.Authorization;
using Volo.Abp.Identity;

namespace FeSekty.Web.Pages.AdminManagement;

[Authorize(IdentityPermissions.Users.Default)]
public class IndexModel : FeSektyPageModel
{
    public void OnGet()
    {
    }
}
