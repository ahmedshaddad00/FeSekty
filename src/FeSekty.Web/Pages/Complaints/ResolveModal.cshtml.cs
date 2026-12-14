using System;
using System.Threading.Tasks;
using FeSekty.Dashboard;
using FeSekty.Permissions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FeSekty.Web.Pages.Complaints;

[Authorize(FeSektyPermissions.Complaints.Manage)]
public class ResolveModalModel : FeSektyPageModel
{
    [BindProperty(SupportsGet = true)]
    public Guid Id { get; set; }

    [BindProperty]
    public ResolveComplaintInput Input { get; set; } = new();

    private readonly IComplaintAppService _complaints;

    public ResolveModalModel(IComplaintAppService complaints)
    {
        _complaints = complaints;
    }

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPostAsync()
    {
        ValidateModel();
        await _complaints.ResolveAsync(Id, Input);
        return NoContent();
    }
}
