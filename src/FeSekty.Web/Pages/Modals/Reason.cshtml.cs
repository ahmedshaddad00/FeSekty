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

    /// <summary>Restriction to apply when Kind is "rider" or "driver".</summary>
    [BindProperty]
    public AccountStatus Status { get; set; } = AccountStatus.Banned;

    public bool CanChooseStatus => Kind is "rider" or "driver";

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
                await (Status switch
                {
                    AccountStatus.Blocked => _riders.BlockAsync(Id, Input),
                    AccountStatus.Suspended => _riders.SuspendAsync(Id, Input),
                    _ => _riders.BanAsync(Id, Input)
                });
                break;
            case "driver":
                await (Status switch
                {
                    AccountStatus.Blocked => _drivers.BlockAsync(Id, Input),
                    AccountStatus.Suspended => _drivers.SuspendAsync(Id, Input),
                    _ => _drivers.BanAsync(Id, Input)
                });
                break;
            case "applicant":
                await _applications.BanAsync(Id, Input);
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
