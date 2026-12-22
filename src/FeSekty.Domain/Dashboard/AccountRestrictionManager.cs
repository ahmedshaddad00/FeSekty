using System;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;

namespace FeSekty.Dashboard;

/// <summary>Tells whether an admin has locked a user out of the mobile app.</summary>
public class AccountRestrictionManager : DomainService
{
    private readonly IRepository<RiderProfile, Guid> _riders;
    private readonly IRepository<DriverProfile, Guid> _drivers;

    public AccountRestrictionManager(IRepository<RiderProfile, Guid> riders, IRepository<DriverProfile, Guid> drivers)
    {
        _riders = riders;
        _drivers = drivers;
    }

    /// <summary>
    /// The message to show to a locked-out user, or null when the user may use the app.
    /// Every restriction of the rider profile locks the whole account. For the driver profile only a ban does;
    /// a blocked or suspended driver can still use the app as a rider.
    /// </summary>
    public virtual async Task<string?> FindRestrictionMessageAsync(Guid userId)
    {
        var rider = await _riders.FindAsync(r => r.UserId == userId);
        if (rider != null && rider.Status != AccountStatus.Active)
        {
            return MessageOf(rider.Status);
        }

        var driver = await _drivers.FindAsync(d => d.UserId == userId);
        return driver?.Status == AccountStatus.Banned ? MessageOf(AccountStatus.Banned) : null;
    }

    private static string MessageOf(AccountStatus status) => $"Your account is {status.ToString().ToLowerInvariant()}.";
}
