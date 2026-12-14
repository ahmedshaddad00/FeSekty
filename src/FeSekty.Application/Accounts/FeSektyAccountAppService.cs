using System.Threading.Tasks;
using FeSekty.Localization;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using Volo.Abp;
using Volo.Abp.Account;
using Volo.Abp.Account.Emailing;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Identity;

namespace FeSekty.Accounts;

/// <summary>Closes ABP's open register API: sign-up must confirm a university e-mail with a code.</summary>
[Dependency(ReplaceServices = true)]
[ExposeServices(typeof(IAccountAppService), typeof(AccountAppService))]
public class FeSektyAccountAppService : AccountAppService
{
    private readonly IStringLocalizer<FeSektyResource> _l;

    public FeSektyAccountAppService(
        IdentityUserManager userManager,
        IIdentityRoleRepository roleRepository,
        IAccountEmailer accountEmailer,
        IdentitySecurityLogManager identitySecurityLogManager,
        IOptions<IdentityOptions> identityOptions,
        IStringLocalizer<FeSektyResource> localizer)
        : base(userManager, roleRepository, accountEmailer, identitySecurityLogManager, identityOptions)
    {
        _l = localizer;
    }

    public override Task<IdentityUserDto> RegisterAsync(RegisterDto input)
    {
        throw new UserFriendlyException(_l["SignUpNeedsCode"]);
    }
}
