using System;
using System.Threading.Tasks;
using FeSekty.Dashboard;
using FeSekty.Permissions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FeSekty.Web.Pages.Settings.Universities;

[Authorize(FeSektyPermissions.Universities.Manage)]
public class EditUniversityModalModel : FeSektyPageModel
{
    [BindProperty(SupportsGet = true)]
    public Guid Id { get; set; }

    [BindProperty]
    public UpdateUniversityDto University { get; set; } = new();

    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;

    private readonly IUniversityAdminAppService _universities;

    public EditUniversityModalModel(IUniversityAdminAppService universities)
    {
        _universities = universities;
    }

    public async Task OnGetAsync()
    {
        var university = await _universities.GetAsync(Id);
        Name = university.Name;
        Code = university.Code;
        University = new UpdateUniversityDto { EmailDomain = university.EmailDomain, IsActive = university.IsActive };
    }

    public async Task<IActionResult> OnPostAsync()
    {
        ValidateModel();
        await _universities.UpdateAsync(Id, University);
        return NoContent();
    }
}
