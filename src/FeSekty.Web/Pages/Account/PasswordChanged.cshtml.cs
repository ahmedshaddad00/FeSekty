using FeSekty.Accounts;
using Microsoft.AspNetCore.Mvc;

namespace FeSekty.Web.Pages.Account;

public class PasswordChangedModel : FeSektyPageModel
{
    [BindProperty(SupportsGet = true)]
    public string? Kind { get; set; }

    public bool IsSignUp => Kind == AccountCodeFlowManager.Register;

    public void OnGet()
    {
    }
}
