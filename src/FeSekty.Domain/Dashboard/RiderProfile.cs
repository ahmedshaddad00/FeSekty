using System;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;

namespace FeSekty.Dashboard;

public class RiderProfile : FullAuditedAggregateRoot<Guid>
{
    public Guid UserId { get; private set; }
    public Guid? UniversityId { get; set; }
    public string? University { get; set; }
    public string? StudentId { get; set; }
    public string? Phone { get; set; }
    public string? Location { get; set; }
    public IdVerificationStatus IdVerification { get; set; }
    public AccountStatus Status { get; private set; }
    public string? BanReason { get; private set; }

    protected RiderProfile()
    {
    }

    public RiderProfile(Guid id, Guid userId) : base(id)
    {
        UserId = userId;
    }

    public void Ban(string reason) => Restrict(AccountStatus.Banned, reason);

    public void Block(string reason) => Restrict(AccountStatus.Blocked, reason);

    public void Suspend(string reason) => Restrict(AccountStatus.Suspended, reason);

    private void Restrict(AccountStatus status, string reason)
    {
        BanReason = Check.NotNullOrWhiteSpace(reason, nameof(reason), DashboardConsts.MaxReasonLength);
        Status = status;
    }

    public void Activate()
    {
        BanReason = null;
        Status = AccountStatus.Active;
    }
}
