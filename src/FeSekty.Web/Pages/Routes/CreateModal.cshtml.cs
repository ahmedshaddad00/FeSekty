using System.Threading.Tasks;
using FeSekty.Dashboard;
using FeSekty.Permissions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FeSekty.Web.Pages.Routes;

[Authorize(FeSektyPermissions.Routes.Create)]
public class CreateModalModel : FeSektyPageModel
{
    [BindProperty]
    public SaveRideRouteDto Route { get; set; } = new();

    private readonly IRideRouteAppService _routes;

    public CreateModalModel(IRideRouteAppService routes)
    {
        _routes = routes;
    }

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPostAsync()
    {
        ValidateModel();
        await _routes.CreateAsync(Route);
        return NoContent();
    }
}
