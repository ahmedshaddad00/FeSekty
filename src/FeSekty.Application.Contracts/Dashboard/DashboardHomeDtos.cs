using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp.Application.Services;

namespace FeSekty.Dashboard;

public class RidesChartDto
{
    public string Period { get; set; } = "week";
    public List<string> Labels { get; set; } = new();
    public List<int> Counts { get; set; } = new();
}

public class DashboardHomeDto
{
    public List<RecentActivityDto> RecentActivity { get; set; } = new();
    public List<TopRouteDto> TopRoutes { get; set; } = new();
    public List<TopDriverDto> TopDrivers { get; set; } = new();
}

public class RecentActivityDto
{
    public DateTime Time { get; set; }
    public string? UserName { get; set; }
    public string? Action { get; set; }
    public string? HttpMethod { get; set; }
    public string? Url { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Subtitle { get; set; }
    public string Icon { get; set; } = "fi fi-bell";
    public string? Link { get; set; }
}

public class TopRouteDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Rides { get; set; }
    public int RidesThisMonth { get; set; }
    public int RidesLastMonth { get; set; }
}

public class TopDriverDto
{
    public Guid UserId { get; set; }
    public string? Name { get; set; }
    public string? LicenseNumber { get; set; }
    public int CompletedRides { get; set; }

    /// <summary>Total trip cost of the completed rides in the period (EGP).</summary>
    public decimal Earnings { get; set; }
    public double? Rating { get; set; }
}

public class ReportDto
{
    public string Period { get; set; } = "week";
    public int TotalRides { get; set; }
    public int CompletedRides { get; set; }
    public int CancelledRides { get; set; }
    public double CompletionRate { get; set; }
    public double? AverageRating { get; set; }
    public int ReviewCount { get; set; }
    public RidesChartDto Chart { get; set; } = new();
    public int PreviousTotalRides { get; set; }
    public double PreviousCompletionRate { get; set; }
    public List<TopDriverDto> TopDrivers { get; set; } = new();
}

public interface IReportAppService : IApplicationService
{
    Task<ReportDto> GetAsync(string? period);
}
