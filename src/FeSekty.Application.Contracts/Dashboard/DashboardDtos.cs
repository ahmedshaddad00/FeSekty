using System;
using System.ComponentModel.DataAnnotations;
using Volo.Abp.Application.Dtos;

namespace FeSekty.Dashboard;

public class DashboardSummaryDto
{
    public int Riders { get; set; }
    public int BannedRiders { get; set; }
    public int Drivers { get; set; }
    public int ActiveDrivers { get; set; }
    public int ActiveRoutes { get; set; }
    public int PendingApplications { get; set; }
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
}
