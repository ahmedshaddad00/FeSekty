using System.ComponentModel.DataAnnotations;
using System.Threading.Tasks;
using FeSekty.Accounts;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp;

namespace FeSekty.Web.Pages.Account;

public class ForgotPasswordModel : FeSektyPageModel
{
    private readonly AccountCodeFlowManager _flow;

    [BindProperty]
    [Required]
    [EmailAddress]
    [StringLength(256)]
    public string Email { get; set; } = string.Empty;

    public string? MaskedEmail { get; private set; }

    public ForgotPasswordModel(AccountCodeFlowManager flow)
    {
        _flow = flow;
    }

    public void OnGet()
    {
    }

    public IActionResult OnPost()
    {
        if (ModelState.IsValid)
        {
            MaskedEmail = Mask(Email.Trim());
        }

        return Page();
    }

    public async Task<IActionResult> OnPostSendAsync()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        try
        {
            await _flow.StartResetAsync(Email);
        }
        catch (UserFriendlyException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            MaskedEmail = Mask(Email.Trim());
            return Page();
        }

        TempData["fs.email"] = Email.Trim();
        return RedirectToPage("./VerifyCode", new { purpose = AccountCodeFlowManager.Reset });
    }

    private static string Mask(string email)
    {
        var at = email.LastIndexOf('@');
        return email[..1] + "***" + email[at..];
    }
}
