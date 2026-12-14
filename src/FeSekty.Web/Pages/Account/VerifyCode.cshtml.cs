using System.Threading.Tasks;
using FeSekty.Accounts;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp;

namespace FeSekty.Web.Pages.Account;

public class VerifyCodeModel : FeSektyPageModel
{
    private readonly AccountCodeFlowManager _flow;

    [BindProperty]
    public string Email { get; set; } = string.Empty;

    [BindProperty(SupportsGet = true)]
    public string Purpose { get; set; } = AccountCodeFlowManager.Reset;

    [BindProperty]
    public string[] Digits { get; set; } = [];

    public string? Info { get; private set; }

    private bool IsSignUp => Purpose == AccountCodeFlowManager.Register;

    public VerifyCodeModel(AccountCodeFlowManager flow)
    {
        _flow = flow;
    }

    public IActionResult OnGet()
    {
        Email = TempData.Peek("fs.email") as string ?? string.Empty;
        return Email.Length == 0 ? Start() : Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (string.IsNullOrWhiteSpace(Email))
        {
            return Start();
        }

        var code = string.Concat(Digits);
        try
        {
            if (IsSignUp)
            {
                await _flow.CompleteSignUpAsync(Email, code);
                return RedirectToPage("./PasswordChanged", new { kind = AccountCodeFlowManager.Register });
            }

            TempData["fs.ticket"] = await _flow.VerifyResetAsync(Email, code);
            return RedirectToPage("./ChangePassword");
        }
        catch (UserFriendlyException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return Page();
        }
    }

    public async Task<IActionResult> OnPostResendAsync()
    {
        if (string.IsNullOrWhiteSpace(Email))
        {
            return Start();
        }

        ModelState.Clear();
        try
        {
            await _flow.ResendAsync(IsSignUp ? AccountCodeFlowManager.Register : AccountCodeFlowManager.Reset, Email);
            Info = L["CodeSent"];
        }
        catch (UserFriendlyException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
        }

        return Page();
    }

    private IActionResult Start() => RedirectToPage(IsSignUp ? "./Register" : "./ForgotPassword");
}
