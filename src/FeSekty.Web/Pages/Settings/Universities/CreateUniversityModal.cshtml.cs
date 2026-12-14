using System.Threading.Tasks;
using FeSekty.Dashboard;
using FeSekty.Permissions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FeSekty.Web.Pages.Settings.Universities;

[Authorize(FeSektyPermissions.Universities.Manage)]
public class CreateUniversityModalModel : FeSektyPageModel
{
    [BindProperty]
    public CreateUniversityDto University { get; set; } = new();

    private readonly IUniversityAdminAppService _universities;

    public CreateUniversityModalModel(IUniversityAdminAppService universities)
    {
        _universities = universities;
    }

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPostAsync()
    {
        ValidateModel();
        await _universities.CreateAsync(University);
        return NoContent();
    }
}
