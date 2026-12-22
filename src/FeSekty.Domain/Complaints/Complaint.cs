using System;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;

namespace FeSekty.Complaints;

/// <summary>A complaint or SOS report raised by a user, handled by an admin.</summary>
public class Complaint : FullAuditedAggregateRoot<Guid>
{
    /// <summary>Short number shown to admins. Assigned by the database.</summary>
    public int Number { get; private set; }

    public Guid FromUserId { get; private set; }
    public Guid? AgainstUserId { get; private set; }
    public Guid? RideId { get; private set; }
    public string Subject { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public ComplaintPriority Priority { get; set; }
    public ComplaintStatus Status { get; private set; }
    public bool IsSos { get; private set; }
    public Guid? ResolvedByUserId { get; private set; }
    public DateTime? ResolvedAt { get; private set; }
    public string? ResolutionNote { get; private set; }

    protected Complaint()
    {
    }

    public Complaint(Guid id, Guid fromUserId, string subject, string? description,
        ComplaintPriority priority, Guid? againstUserId = null, Guid? rideId = null, bool isSos = false) : base(id)
    {
        FromUserId = fromUserId;
        AgainstUserId = againstUserId;
        RideId = rideId;
        Subject = Check.NotNullOrWhiteSpace(subject, nameof(subject), ComplaintConsts.MaxSubjectLength).Trim();
        Description = Check.Length(description, nameof(description), ComplaintConsts.MaxDescriptionLength);
        IsSos = isSos;
        Priority = isSos ? ComplaintPriority.High : priority;
    }

    public void StartReview()
    {
        EnsureNotResolved();
        Status = ComplaintStatus.InReview;
    }

    public void Resolve(Guid resolvedByUserId, DateTime now, string? note)
    {
        EnsureNotResolved();
        Status = ComplaintStatus.Resolved;
        ResolvedByUserId = resolvedByUserId;
        ResolvedAt = now;
        ResolutionNote = Check.Length(note, nameof(note), ComplaintConsts.MaxResolutionNoteLength);
    }

    private void EnsureNotResolved()
    {
        if (Status == ComplaintStatus.Resolved)
        {
            throw new BusinessException(FeSektyDomainErrorCodes.ComplaintAlreadyResolved);
        }
    }
}
