using System.ComponentModel.DataAnnotations;
using System.Threading.Tasks;
using FeSekty.Accounts;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp;
using Volo.Abp.Account.Settings;
using Volo.Abp.Settings;

namespace FeSekty.Web.Pages.Account;

public class RegisterModel : FeSektyPageModel
{
    private readonly AccountCodeFlowManager _flow;

    [BindProperty]
    public RegisterInput Input { get; set; } = new();

    public bool Enabled { get; private set; }

    public RegisterModel(AccountCodeFlowManager flow)
    {
        _flow = flow;
    }

    public async Task OnGetAsync()
    {
        Enabled = await SettingProvider.IsTrueAsync(AccountSettingNames.IsSelfRegistrationEnabled);
    }

    public async Task<IActionResult> OnPostAsync()
    {
        await OnGetAsync();
        if (!Enabled || !ModelState.IsValid)
        {
            return Page();
        }

        try
        {
            await _flow.StartSignUpAsync(Input.FullName, Input.Email, Input.Phone, Input.Password);
        }
        catch (UserFriendlyException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return Page();
        }

        TempData["fs.email"] = Input.Email.Trim();
        return RedirectToPage("./VerifyCode", new { purpose = AccountCodeFlowManager.Register });
    }

    public class RegisterInput
    {
        [Required]
        [StringLength(128)]
        public string FullName { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        [StringLength(256)]
        public string Email { get; set; } = string.Empty;

        [Required]
        [RegularExpression(@"^\+?[0-9 ]{8,16}$")]
        public string Phone { get; set; } = string.Empty;

        [Required]
        [StringLength(128)]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;
    }
}
