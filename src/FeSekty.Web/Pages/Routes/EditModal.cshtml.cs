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

    [BindProperty]
    public bool IsActive { get; set; }

    public string Code { get; set; } = string.Empty;

    private readonly IRideRouteAppService _routes;

    public EditModalModel(IRideRouteAppService routes)
    {
        _routes = routes;
    }

    public async Task OnGetAsync()
    {
        var route = await _routes.GetAsync(Id);
        Route = new SaveRideRouteDto { Name = route.Name, DistanceKm = route.DistanceKm };
        IsActive = route.Status == RideRouteStatus.Active;
        Code = route.Code;
    }

    public async Task<IActionResult> OnPostAsync()
    {
        ValidateModel();
        var updated = await _routes.UpdateAsync(Id, Route);
        var wasActive = updated.Status == RideRouteStatus.Active;
        if (IsActive && !wasActive)
        {
            await _routes.ActivateAsync(Id);
        }
        else if (!IsActive && wasActive)
        {
            await _routes.DeactivateAsync(Id);
        }

        return NoContent();
    }
}
