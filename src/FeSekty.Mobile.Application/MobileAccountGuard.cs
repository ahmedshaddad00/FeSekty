using System.Threading.Tasks;
using FeSekty.Dashboard;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Users;

namespace FeSekty.Mobile;

public class MobileAccountGuard : IMobileAccountGuard, ITransientDependency
{
    private readonly ICurrentUser _currentUser;
    private readonly AccountRestrictionManager _restrictions;

    public MobileAccountGuard(ICurrentUser currentUser, AccountRestrictionManager restrictions)
    {
        _currentUser = currentUser;
        _restrictions = restrictions;
    }

    public async Task CheckAsync()
    {
        if (_currentUser.Id == null)
        {
            return;
        }

        var message = await _restrictions.FindRestrictionMessageAsync(_currentUser.Id.Value);
        if (message != null)
        {
            throw new UserFriendlyException(message, FeSektyDomainErrorCodes.AccountRestricted);
        }
    }
}
