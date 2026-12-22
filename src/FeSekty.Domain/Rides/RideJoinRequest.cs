using System;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;

namespace FeSekty.Rides;

/// <summary>A student's request to join a ride. The ride owner accepts or rejects it.</summary>
public class RideJoinRequest : FullAuditedAggregateRoot<Guid>
{
    /// <summary>Short number shown to admins. Assigned by the database.</summary>
    public int Number { get; private set; }

    public Guid RideId { get; private set; }
    public Guid RiderUserId { get; private set; }
    public RideJoinRequestStatus Status { get; private set; }
    public DateTime? DecidedAt { get; private set; }

    protected RideJoinRequest()
    {
    }

    public RideJoinRequest(Guid id, Guid rideId, Guid riderUserId) : base(id)
    {
        RideId = rideId;
        RiderUserId = riderUserId;
    }

    public void Accept(Ride ride, DateTime now)
    {
        EnsurePending();
        ride.TakeSeat();
        Status = RideJoinRequestStatus.Accepted;
        DecidedAt = now;
    }

    public void Reject(DateTime now)
    {
        EnsurePending();
        Status = RideJoinRequestStatus.Rejected;
        DecidedAt = now;
    }

    private void EnsurePending()
    {
        if (Status != RideJoinRequestStatus.Pending)
        {
            throw new BusinessException(FeSektyDomainErrorCodes.JoinRequestAlreadyDecided);
        }
    }
}
