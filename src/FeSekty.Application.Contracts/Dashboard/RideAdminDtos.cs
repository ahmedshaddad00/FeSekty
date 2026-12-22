using System;
using FeSekty.Rides;
using Volo.Abp.Application.Dtos;

namespace FeSekty.Dashboard;

public class RideListInput : PagedAndSortedResultRequestDto
{
    public string? Filter { get; set; }
    public RideStatus? Status { get; set; }
    public DateTime? From { get; set; }

    /// <summary>Last day included.</summary>
    public DateTime? To { get; set; }
}

public class RideAdminDto : EntityDto<Guid>
{
    public int Number { get; set; }
    public Guid DriverUserId { get; set; }
    public string? DriverName { get; set; }
    public string? DriverEmail { get; set; }
    public string? RiderNames { get; set; }
    public string PickupPoint { get; set; } = string.Empty;
    public string Destination { get; set; } = string.Empty;
    public DateOnly? FirstDate { get; set; }
    public TimeOnly? PickupTime { get; set; }
    public int DayCount { get; set; }
    public int Seats { get; set; }
    public int SeatsTaken { get; set; }
    public decimal TotalTripCost { get; set; }
    public string Currency { get; set; } = string.Empty;
    public RideStatus Status { get; set; }
    public DateTime CreationTime { get; set; }
}

public class RideStatsDto
{
    public int Total { get; set; }
    public int Active { get; set; }
    public int InProgress { get; set; }
    public int Completed { get; set; }
    public int Cancelled { get; set; }
    public int ThisMonth { get; set; }
    public int LastMonth { get; set; }
}

public class RideRequestListInput : PagedAndSortedResultRequestDto
{
    public string? Filter { get; set; }
    public RideJoinRequestStatus? Status { get; set; }
    public DateTime? From { get; set; }

    /// <summary>Last day included.</summary>
    public DateTime? To { get; set; }
}

public class RideRequestDto : EntityDto<Guid>
{
    public int Number { get; set; }
    public Guid RideId { get; set; }
    public Guid RiderUserId { get; set; }
    public string? RiderName { get; set; }
    public string? RiderEmail { get; set; }
    public string? DriverName { get; set; }
    public string PickupPoint { get; set; } = string.Empty;
    public string Destination { get; set; } = string.Empty;
    public RideJoinRequestStatus Status { get; set; }
    public DateTime? DecidedAt { get; set; }
    public DateTime CreationTime { get; set; }
}

public class RideRequestStatsDto
{
    public int Total { get; set; }
    public int Pending { get; set; }
    public int Accepted { get; set; }
    public int Rejected { get; set; }
    public int Cancelled { get; set; }

    /// <summary>Growth of the total since yesterday, in percent.</summary>
    public int TotalGrowthPercent { get; set; }
}
