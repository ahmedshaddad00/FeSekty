using System;
using System.Threading.Tasks;
using FeSekty.Dashboard;
using FeSekty.Permissions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FeSekty.Controllers;

[Authorize(FeSektyPermissions.Dashboard)]
[ApiExplorerSettings(IgnoreApi = true)]
[Route("api/app/admin-profile/photo/{userId}")]
public class AdminProfilePhotoController : FeSektyController
{
    private readonly IAdminProfileAppService _profiles;

    public AdminProfilePhotoController(IAdminProfileAppService profiles)
    {
        _profiles = profiles;
    }

    [HttpGet]
    [ResponseCache(NoStore = true)]
    public async Task<IActionResult> GetAsync(Guid userId)
    {
        var photo = await _profiles.GetPhotoAsync(userId);
        if (photo == null)
        {
            return NotFound();
        }

        return File(photo.GetStream(), photo.ContentType ?? "image/jpeg");
    }
}
