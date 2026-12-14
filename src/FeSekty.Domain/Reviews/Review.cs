using System;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;

namespace FeSekty.Reviews;

/// <summary>A rating one ride participant gives another after a ride.</summary>
public class Review : FullAuditedAggregateRoot<Guid>
{
    public Guid RideId { get; private set; }
    public Guid ReviewerUserId { get; private set; }
    public Guid TargetUserId { get; private set; }
    public ReviewTargetRole TargetRole { get; private set; }
    public int Stars { get; private set; }
    public string? Comment { get; private set; }
    public bool IsFlagged { get; private set; }

    protected Review()
    {
    }

    public Review(Guid id, Guid rideId, Guid reviewerUserId, Guid targetUserId, ReviewTargetRole targetRole,
        int stars, string? comment) : base(id)
    {
        if (stars < ReviewConsts.MinStars || stars > ReviewConsts.MaxStars)
        {
            throw new BusinessException(FeSektyDomainErrorCodes.InvalidReviewStars)
                .WithData("min", ReviewConsts.MinStars).WithData("max", ReviewConsts.MaxStars);
        }
        RideId = rideId;
        ReviewerUserId = reviewerUserId;
        TargetUserId = targetUserId;
        TargetRole = targetRole;
        Stars = stars;
        Comment = Check.Length(comment, nameof(comment), ReviewConsts.MaxCommentLength);
    }

    public void Flag() => IsFlagged = true;

    public void Unflag() => IsFlagged = false;
}
