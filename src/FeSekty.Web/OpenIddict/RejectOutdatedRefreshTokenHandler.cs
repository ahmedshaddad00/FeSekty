using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using OpenIddict.Abstractions;
using OpenIddict.Server;
using static OpenIddict.Server.OpenIddictServerEvents;
using IdentityUser = Volo.Abp.Identity.IdentityUser;

namespace FeSekty.Web.OpenIddict;

/// <summary>
/// Refuses refresh tokens issued before the user's password was changed or reset.
/// The refresh token carries the security stamp of its sign-in, and every password change replaces the stamp.
/// </summary>
public class RejectOutdatedRefreshTokenHandler : IOpenIddictServerHandler<ProcessSignInContext>
{
    public static OpenIddictServerHandlerDescriptor Descriptor { get; } =
        OpenIddictServerHandlerDescriptor.CreateBuilder<ProcessSignInContext>()
            .UseScopedHandler<RejectOutdatedRefreshTokenHandler>()
            .SetOrder(RejectRestrictedAccountHandler.Descriptor.Order + 1)
            .SetType(OpenIddictServerHandlerType.Custom)
            .Build();

    private readonly SignInManager<IdentityUser> _signInManager;

    public RejectOutdatedRefreshTokenHandler(SignInManager<IdentityUser> signInManager)
    {
        _signInManager = signInManager;
    }

    public async ValueTask HandleAsync(ProcessSignInContext context)
    {
        if (context.Request?.IsRefreshTokenGrantType() != true)
        {
            return;
        }

        if (await _signInManager.ValidateSecurityStampAsync(context.Principal) == null)
        {
            context.Reject(OpenIddictConstants.Errors.InvalidGrant, "Your session has ended. Sign in again.");
        }
    }
}
