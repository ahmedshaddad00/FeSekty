using System;
using System.Threading.Tasks;
using FeSekty.Dashboard;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FeSekty.Web.Pages.Modals;

// Permissions are enforced by the application services called below.
[Authorize]
public class ReasonModel : FeSektyPageModel
{
    [BindProperty(SupportsGet = true)]
    public string Kind { get; set; } = string.Empty;

    [BindProperty(SupportsGet = true)]
    public Guid Id { get; set; }

    [BindProperty]
    public ReasonInput Input { get; set; } = new();

    private readonly IRiderAppService _riders;
    private readonly IDriverAppService _drivers;
    private readonly IDriverApplicationAppService _applications;

    public ReasonModel(IRiderAppService riders, IDriverAppService drivers, IDriverApplicationAppService applications)
    {
        _riders = riders;
        _drivers = drivers;
        _applications = applications;
    }

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPostAsync()
    {
        ValidateModel();

        switch (Kind)
        {
            case "rider":
                await _riders.BanAsync(Id, Input);
                break;
            case "driver":
                await _drivers.BanAsync(Id, Input);
                break;
            case "application":
                await _applications.RejectAsync(Id, Input);
                break;
            default:
                return BadRequest();
        }

        return NoContent();
    }
}
