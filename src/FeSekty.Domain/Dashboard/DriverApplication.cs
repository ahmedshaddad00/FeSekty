using System;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;

namespace FeSekty.Dashboard;

public class DriverApplication : FullAuditedAggregateRoot<Guid>
{
    public Guid UserId { get; private set; }
    public string FullName { get; set; } = string.Empty;
    public string UniversityEmail { get; set; } = string.Empty;
    public string University { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string LicenseNumber { get; set; } = string.Empty;
    public string VehicleModel { get; set; } = string.Empty;
    public string PlateNumber { get; set; } = string.Empty;
    public int Seats { get; set; }
    public string? LicenseFile { get; set; }
    public string? CarPhotoFile { get; set; }
    public DriverApplicationStatus Status { get; private set; }
    public Guid? ReviewedByUserId { get; private set; }
    public DateTime? ReviewedAt { get; private set; }
    public string? RejectReason { get; private set; }

    protected DriverApplication()
    {
    }

    public DriverApplication(Guid id, Guid userId) : base(id)
    {
        UserId = userId;
    }

    public void Approve(Guid adminId, DateTime now)
    {
        Review(DriverApplicationStatus.Approved, adminId, now);
    }

    public void Reject(Guid adminId, string reason, DateTime now)
    {
        Check.NotNullOrWhiteSpace(reason, nameof(reason), DashboardConsts.MaxReasonLength);
        Review(DriverApplicationStatus.Rejected, adminId, now);
        RejectReason = reason;
    }

    private void Review(DriverApplicationStatus status, Guid adminId, DateTime now)
    {
        if (Status != DriverApplicationStatus.Pending)
        {
            throw new BusinessException(FeSektyDomainErrorCodes.ApplicationAlreadyReviewed);
        }

        Status = status;
        ReviewedByUserId = adminId;
        ReviewedAt = now;
    }
}
