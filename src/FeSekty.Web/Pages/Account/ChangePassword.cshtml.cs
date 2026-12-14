using System.Threading.Tasks;
using FeSekty.Accounts;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp;

namespace FeSekty.Web.Pages.Account;

public class ChangePasswordModel : FeSektyPageModel
{
    private readonly AccountCodeFlowManager _flow;

    [BindProperty]
    public string Ticket { get; set; } = string.Empty;

    [BindProperty]
    public string NewPassword { get; set; } = string.Empty;

    [BindProperty]
    public string ConfirmPassword { get; set; } = string.Empty;

    public ChangePasswordModel(AccountCodeFlowManager flow)
    {
        _flow = flow;
    }

    public IActionResult OnGet()
    {
        Ticket = TempData.Peek("fs.ticket") as string ?? string.Empty;
        return Ticket.Length == 0 ? RedirectToPage("./ForgotPassword") : Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        ModelState.Clear();
        if (NewPassword != ConfirmPassword || string.IsNullOrEmpty(NewPassword))
        {
            ModelState.AddModelError(string.Empty, L["PasswordsDoNotMatch"]);
            return Page();
        }

        try
        {
            await _flow.ChangePasswordAsync(Ticket, NewPassword);
        }
        catch (UserFriendlyException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return Page();
        }

        TempData.Remove("fs.ticket");
        TempData.Remove("fs.email");
        return RedirectToPage("./PasswordChanged");
    }
}
