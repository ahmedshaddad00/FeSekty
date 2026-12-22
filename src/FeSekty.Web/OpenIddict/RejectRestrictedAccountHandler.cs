using System;
using System.Threading.Tasks;
using FeSekty.Dashboard;
using OpenIddict.Abstractions;
using OpenIddict.Server;
using static OpenIddict.Server.OpenIddictServerEvents;

namespace FeSekty.Web.OpenIddict;

/// <summary>
/// Issues no tokens to accounts restricted by an admin, for sign-in and refresh alike.
/// Runs after the password is checked, so the answer does not reveal the state of someone else's account.
/// </summary>
public class RejectRestrictedAccountHandler : IOpenIddictServerHandler<ProcessSignInContext>
{
    // Before the refresh token is redeemed, so it still works if the account is activated again.
    public static OpenIddictServerHandlerDescriptor Descriptor { get; } =
        OpenIddictServerHandlerDescriptor.CreateBuilder<ProcessSignInContext>()
            .UseScopedHandler<RejectRestrictedAccountHandler>()
            .SetOrder(OpenIddictServerHandlers.ValidateSignInDemand.Descriptor.Order + 500)
            .SetType(OpenIddictServerHandlerType.Custom)
            .Build();

    private readonly AccountRestrictionManager _restrictions;

    public RejectRestrictedAccountHandler(AccountRestrictionManager restrictions)
    {
        _restrictions = restrictions;
    }

    public async ValueTask HandleAsync(ProcessSignInContext context)
    {
        // The subject is not a user id for client_credentials tokens.
        if (!Guid.TryParse(context.Principal?.GetClaim(OpenIddictConstants.Claims.Subject), out var userId))
        {
            return;
        }

        var message = await _restrictions.FindRestrictionMessageAsync(userId);
        if (message != null)
        {
            context.Reject(OpenIddictConstants.Errors.InvalidGrant, message);
        }
    }
}
