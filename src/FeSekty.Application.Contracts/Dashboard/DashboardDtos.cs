using System;
using System.ComponentModel.DataAnnotations;
using Volo.Abp.Application.Dtos;

namespace FeSekty.Dashboard;

public class DashboardSummaryDto
{
    public int Riders { get; set; }
    public int ActiveRiders { get; set; }
    public int BannedRiders { get; set; }
    public int PendingIdVerification { get; set; }
    public int Drivers { get; set; }
    public int ActiveDrivers { get; set; }
    public int OnlineDrivers { get; set; }
    public int BannedDrivers { get; set; }
    public int Routes { get; set; }
    public int ActiveRoutes { get; set; }
    public int InactiveRoutes { get; set; }
    public int Applications { get; set; }
    public int PendingApplications { get; set; }
    public int ApprovedApplications { get; set; }
    public int RejectedApplications { get; set; }
    public int Rides { get; set; }
    public int RidesThisMonth { get; set; }
    public int RidesLastMonth { get; set; }
    public int OpenComplaints { get; set; }
    public int PendingRequests { get; set; }
    public int FlaggedReviews { get; set; }

    /// <summary>Riders plus drivers.</summary>
    public int TotalUsers { get; set; }
    public int NewUsersThisMonth { get; set; }
    public int NewActiveDriversThisMonth { get; set; }
    public int NewActiveRoutesThisMonth { get; set; }
    public int NewUsersLastMonth { get; set; }
    public int NewActiveDriversLastMonth { get; set; }
    public int NewActiveRoutesLastMonth { get; set; }
}

public class ReasonInput
{
    [Required]
    [StringLength(DashboardConsts.MaxReasonLength)]
    public string Reason { get; set; } = string.Empty;
}

public class AccountListInput : PagedAndSortedResultRequestDto
{
    public string? Filter { get; set; }
    public AccountStatus? Status { get; set; }
}

public class RiderDto : EntityDto<Guid>
{
    public string? Name { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? University { get; set; }
    public string? StudentId { get; set; }
    public string? Location { get; set; }
    public IdVerificationStatus IdVerification { get; set; }
    public AccountStatus Status { get; set; }
    public string? BanReason { get; set; }
    public DateTime CreationTime { get; set; }
    public int Rides { get; set; }
}

public class RiderListInput : AccountListInput
{
    public string? University { get; set; }
    public DateTime? From { get; set; }

    /// <summary>Last day included.</summary>
    public DateTime? To { get; set; }
    public IdVerificationStatus? IdVerification { get; set; }
}

public class RiderStatsDto
{
    public int Total { get; set; }
    public int TotalGrowthPercent { get; set; }
    public int ActiveToday { get; set; }
    public int Active { get; set; }

    /// <summary>Growth of active accounts since yesterday, in percent.</summary>
    public int ActiveGrowthPercent { get; set; }
    public int Blocked { get; set; }
    public int Suspended { get; set; }
    public int Banned { get; set; }
    public int PendingIdVerification { get; set; }
}

public class DriverDto : EntityDto<Guid>
{
    public string? Name { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? University { get; set; }
    public string? LicenseNumber { get; set; }
    public string? VehicleModel { get; set; }
    public string? PlateNumber { get; set; }
    public int Seats { get; set; }
    public bool DocumentsComplete { get; set; }
    public double? Rating { get; set; }
    public DriverAvailability Availability { get; set; }
    public AccountStatus Status { get; set; }
    public string? BanReason { get; set; }
    public DateTime CreationTime { get; set; }
    public int Rides { get; set; }
    public bool HasLicenseFile { get; set; }
    public bool HasCarPhoto { get; set; }

    /// <summary>True for a pending applicant without a driver profile; Id is then the application id.</summary>
    public bool IsApplicant { get; set; }
}

public class DriverListInput : AccountListInput
{
    public DriverAvailability? Availability { get; set; }

    /// <summary>Only applicants waiting for review.</summary>
    public bool PendingOnly { get; set; }
}

public class DriverStatsDto
{
    public int Total { get; set; }
    public int TotalGrowthPercent { get; set; }
    public int OnlineNow { get; set; }
    public int PendingApplications { get; set; }
    public int GrantedApplications { get; set; }
}

public class DriverApplicationListInput : PagedAndSortedResultRequestDto
{
    public string? Filter { get; set; }
    public DriverApplicationStatus? Status { get; set; }
}

public class DriverApplicationDto : EntityDto<Guid>
{
    public Guid UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string UniversityEmail { get; set; } = string.Empty;
    public string University { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string LicenseNumber { get; set; } = string.Empty;
    public string VehicleModel { get; set; } = string.Empty;
    public string PlateNumber { get; set; } = string.Empty;
    public int Seats { get; set; }
    public DriverApplicationStatus Status { get; set; }
    public string? RejectReason { get; set; }
    public DateTime CreationTime { get; set; }
}

public class CreateDriverApplicationDto
{
    [Required]
    public Guid UserId { get; set; }

    [Required, StringLength(DashboardConsts.MaxNameLength)]
    public string FullName { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(DashboardConsts.MaxEmailLength)]
    public string UniversityEmail { get; set; } = string.Empty;

    [Required, StringLength(DashboardConsts.MaxNameLength)]
    public string University { get; set; } = string.Empty;

    [StringLength(DashboardConsts.MaxPhoneLength)]
    public string? Phone { get; set; }

    [Required, StringLength(DashboardConsts.MaxCodeLength)]
    public string LicenseNumber { get; set; } = string.Empty;

    [Required, StringLength(DashboardConsts.MaxNameLength)]
    public string VehicleModel { get; set; } = string.Empty;

    [Required, StringLength(DashboardConsts.MaxCodeLength)]
    public string PlateNumber { get; set; } = string.Empty;

    [Range(1, 14)]
    public int Seats { get; set; } = 4;
}

public class RideRouteListInput : PagedAndSortedResultRequestDto
{
    public string? Filter { get; set; }
    public RideRouteStatus? Status { get; set; }
}

public class RideRouteDto : EntityDto<Guid>
{
    public string Name { get; set; } = string.Empty;
    public double DistanceKm { get; set; }
    public RideRouteStatus Status { get; set; }
    public string Code { get; set; } = string.Empty;
    public int RidesCount { get; set; }
    public int DriversCount { get; set; }
    public DateTime CreationTime { get; set; }
}

public class RideRouteStatsDto
{
    public int Total { get; set; }
    public int Active { get; set; }
    public int Inactive { get; set; }
    public int CreatedThisMonth { get; set; }
    public int CreatedLastMonth { get; set; }
}

public class SaveRideRouteDto
{
    [Required, StringLength(DashboardConsts.MaxNameLength)]
    public string Name { get; set; } = string.Empty;

    [Range(0.1, 2000)]
    public double DistanceKm { get; set; }
}

public class AuditLogListInput : PagedResultRequestDto
{
    public string? UserName { get; set; }

    /// <summary>Free-text search over admin, action, target and IP.</summary>
    public string? Filter { get; set; }

    /// <summary>logins | approvals | changes | deletions (null = all).</summary>
    public string? Status { get; set; }
}

public class AuditLogItemDto : EntityDto<Guid>
{
    public DateTime ExecutionTime { get; set; }
    public string? UserName { get; set; }
    public string? HttpMethod { get; set; }
    public string? Url { get; set; }
    public int? HttpStatusCode { get; set; }
    public string? Action { get; set; }
    public string? ClientIpAddress { get; set; }
    public string? ActionText { get; set; }
    public string? Target { get; set; }
    public string? Category { get; set; }
}
