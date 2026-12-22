using System;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;

namespace FeSekty.Dashboard;

public class DriverProfile : FullAuditedAggregateRoot<Guid>
{
    public Guid UserId { get; private set; }
    public string? University { get; set; }
    public string? Phone { get; set; }
    public string LicenseNumber { get; set; } = string.Empty;
    public string VehicleModel { get; set; } = string.Empty;
    public string PlateNumber { get; set; } = string.Empty;
    public int Seats { get; set; }
    public string? LicenseFile { get; set; }
    public string? CarPhotoFile { get; set; }
    public bool DocumentsComplete { get; set; }
    public double? Rating { get; set; }
    public DriverAvailability Availability { get; set; }
    public AccountStatus Status { get; private set; }
    public string? BanReason { get; private set; }

    protected DriverProfile()
    {
    }

    public DriverProfile(Guid id, Guid userId) : base(id)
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
        Availability = DriverAvailability.Offline;
    }

    public void Activate()
    {
        BanReason = null;
        Status = AccountStatus.Active;
    }
}
