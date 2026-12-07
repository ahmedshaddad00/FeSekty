using System;
using System.Threading.Tasks;
using FeSekty.Dashboard;
using FeSekty.Permissions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FeSekty.Web.Pages.Routes;

[Authorize(FeSektyPermissions.Routes.Edit)]
public class EditModalModel : FeSektyPageModel
{
    [BindProperty(SupportsGet = true)]
    public Guid Id { get; set; }

    [BindProperty]
    public SaveRideRouteDto Route { get; set; } = new();

    private readonly IRideRouteAppService _routes;

    public EditModalModel(IRideRouteAppService routes)
    {
        _routes = routes;
    }

    public async Task OnGetAsync()
    {
        var route = await _routes.GetAsync(Id);
        Route = new SaveRideRouteDto { Name = route.Name, DistanceKm = route.DistanceKm };
    }

    public async Task<IActionResult> OnPostAsync()
    {
        ValidateModel();
        await _routes.UpdateAsync(Id, Route);
        return NoContent();
    }
}
