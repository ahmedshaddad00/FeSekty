using System;
using System.Collections.Generic;
using System.Linq;
using Volo.Abp;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Entities.Auditing;

namespace FeSekty.Rides;

/// <summary>A ride a student driver offers to the university on one or more days.</summary>
public class Ride : FullAuditedAggregateRoot<Guid>
{
    /// <summary>Short number shown to admins. Assigned by the database.</summary>
    public int Number { get; private set; }

    public Guid DriverUserId { get; private set; }
    public Guid UniversityId { get; private set; }
    public Guid? RouteId { get; private set; }

    public string PickupPoint { get; private set; } = string.Empty;
    public double? PickupLatitude { get; private set; }
    public double? PickupLongitude { get; private set; }

    public string Destination { get; private set; } = string.Empty;
    public double? DestinationLatitude { get; private set; }
    public double? DestinationLongitude { get; private set; }

    public int Seats { get; private set; }
    public int SeatsTaken { get; private set; }
    public decimal TotalTripCost { get; private set; }
    public string Currency { get; private set; } = "EGP";
    public RideStatus Status { get; private set; }

    public ICollection<RideDay> Days { get; private set; } = new List<RideDay>();

    public int SeatsLeft => Math.Max(0, Seats - SeatsTaken);

    protected Ride()
    {
    }

    public Ride(Guid id, Guid driverUserId, Guid universityId, string pickupPoint, string destination,
        int seats, decimal totalTripCost, string currency) : base(id)
    {
        DriverUserId = driverUserId;
        UniversityId = universityId;
        PickupPoint = Check.NotNullOrWhiteSpace(pickupPoint, nameof(pickupPoint), RideConsts.MaxPlaceLength).Trim();
        Destination = Check.NotNullOrWhiteSpace(destination, nameof(destination), RideConsts.MaxPlaceLength).Trim();
        if (seats < 1 || seats > RideConsts.MaxSeats)
        {
            throw new BusinessException(FeSektyDomainErrorCodes.InvalidSeats).WithData("max", RideConsts.MaxSeats);
        }
        Seats = seats;
        TotalTripCost = totalTripCost;
        Currency = Check.NotNullOrWhiteSpace(currency, nameof(currency), RideConsts.MaxCurrencyLength);
    }

    public void SetPickupCoordinates(double? latitude, double? longitude)
    {
        PickupLatitude = latitude;
        PickupLongitude = longitude;
    }

    public void SetDestinationCoordinates(double? latitude, double? longitude)
    {
        DestinationLatitude = latitude;
        DestinationLongitude = longitude;
    }

    public void AddDay(Guid id, DateOnly date, TimeOnly pickupTime)
    {
        if (Days.Any(d => d.Date == date))
        {
            throw new BusinessException(FeSektyDomainErrorCodes.DuplicateRideDay).WithData("date", date.ToString("yyyy-MM-dd"));
        }
        Days.Add(new RideDay(id, Id, date, pickupTime));
    }

    public void TakeSeat()
    {
        if (Status != RideStatus.Active)
        {
            throw new BusinessException(FeSektyDomainErrorCodes.RideNotActive);
        }
        if (SeatsLeft <= 0)
        {
            throw new BusinessException(FeSektyDomainErrorCodes.RideFull);
        }
        SeatsTaken++;
    }

    public void ReleaseSeat()
    {
        if (SeatsTaken > 0)
        {
            SeatsTaken--;
        }
    }

    public void SetRoute(Guid? routeId) => RouteId = routeId;

    public void Cancel() => Status = RideStatus.Cancelled;

    public void Start()
    {
        if (Status != RideStatus.Active)
        {
            throw new BusinessException(FeSektyDomainErrorCodes.InvalidRideStatusChange).WithData("status", Status);
        }
        Status = RideStatus.InProgress;
    }

    public void Complete()
    {
        if (Status != RideStatus.Active && Status != RideStatus.InProgress)
        {
            throw new BusinessException(FeSektyDomainErrorCodes.InvalidRideStatusChange).WithData("status", Status);
        }
        Status = RideStatus.Completed;
    }
}

public class RideDay : Entity<Guid>
{
    public Guid RideId { get; private set; }
    public DateOnly Date { get; private set; }
    public TimeOnly PickupTime { get; private set; }

    protected RideDay()
    {
    }

    internal RideDay(Guid id, Guid rideId, DateOnly date, TimeOnly pickupTime) : base(id)
    {
        RideId = rideId;
        Date = date;
        PickupTime = pickupTime;
    }
}
