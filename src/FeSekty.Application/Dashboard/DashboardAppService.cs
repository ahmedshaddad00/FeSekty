using System;
using System.Linq;
using System.Threading.Tasks;
using FeSekty.Complaints;
using FeSekty.Notifications;
using FeSekty.Permissions;
using FeSekty.Reviews;
using FeSekty.Rides;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Identity;

namespace FeSekty.Dashboard;

[Authorize(FeSektyPermissions.Dashboard)]
public class DashboardAppService : FeSektyAppService, IDashboardAppService
{
    private readonly IRepository<RiderProfile, Guid> _riders;
    private readonly IRepository<DriverProfile, Guid> _drivers;
    private readonly IRepository<RideRoute, Guid> _routes;
    private readonly IRepository<DriverApplication, Guid> _applications;
    private readonly IRepository<Ride, Guid> _rides;
    private readonly IRepository<Complaint, Guid> _complaints;
    private readonly IRepository<RideJoinRequest, Guid> _requests;
    private readonly IRepository<Review, Guid> _reviews;
    private readonly IRepository<IdentityUser, Guid> _users;
    private readonly IRepository<Notification, Guid> _notifications;

    public DashboardAppService(
        IRepository<RiderProfile, Guid> riders,
        IRepository<DriverProfile, Guid> drivers,
        IRepository<RideRoute, Guid> routes,
        IRepository<DriverApplication, Guid> applications,
        IRepository<Ride, Guid> rides,
        IRepository<Complaint, Guid> complaints,
        IRepository<RideJoinRequest, Guid> requests,
        IRepository<Review, Guid> reviews,
        IRepository<IdentityUser, Guid> users,
        IRepository<Notification, Guid> notifications)
    {
        _riders = riders;
        _drivers = drivers;
        _routes = routes;
        _applications = applications;
        _rides = rides;
        _complaints = complaints;
        _requests = requests;
        _reviews = reviews;
        _users = users;
        _notifications = notifications;
    }

    public async Task<DashboardSummaryDto> GetSummaryAsync()
    {
        var now = Clock.Now;
        var monthStart = new DateTime(now.Year, now.Month, 1);
        var lastMonthStart = monthStart.AddMonths(-1);

        return new DashboardSummaryDto
        {
            Riders = await _riders.CountAsync(),
            ActiveRiders = await _riders.CountAsync(x => x.Status == AccountStatus.Active),
            BannedRiders = await _riders.CountAsync(x => x.Status == AccountStatus.Banned),
            PendingIdVerification = await _riders.CountAsync(x => x.IdVerification == IdVerificationStatus.Pending),
            Drivers = await _drivers.CountAsync(),
            ActiveDrivers = await _drivers.CountAsync(x => x.Status == AccountStatus.Active),
            OnlineDrivers = await _drivers.CountAsync(x => x.Availability == DriverAvailability.Online && x.Status == AccountStatus.Active),
            BannedDrivers = await _drivers.CountAsync(x => x.Status == AccountStatus.Banned),
            Routes = await _routes.CountAsync(),
            ActiveRoutes = await _routes.CountAsync(x => x.Status == RideRouteStatus.Active),
            InactiveRoutes = await _routes.CountAsync(x => x.Status == RideRouteStatus.Inactive),
            Applications = await _applications.CountAsync(),
            PendingApplications = await _applications.CountAsync(x => x.Status == DriverApplicationStatus.Pending),
            ApprovedApplications = await _applications.CountAsync(x => x.Status == DriverApplicationStatus.Approved),
            RejectedApplications = await _applications.CountAsync(x => x.Status == DriverApplicationStatus.Rejected),
            Rides = await _rides.CountAsync(),
            RidesThisMonth = await _rides.CountAsync(x => x.CreationTime >= monthStart),
            RidesLastMonth = await _rides.CountAsync(x => x.CreationTime >= lastMonthStart && x.CreationTime < monthStart),
            OpenComplaints = await _complaints.CountAsync(x => x.Status == ComplaintStatus.Open),
            PendingRequests = await _requests.CountAsync(x => x.Status == RideJoinRequestStatus.Pending),
            FlaggedReviews = await _reviews.CountAsync(x => x.IsFlagged),
            TotalUsers = await _riders.CountAsync() + await _drivers.CountAsync(),
            NewUsersThisMonth = await _riders.CountAsync(x => x.CreationTime >= monthStart)
                + await _drivers.CountAsync(x => x.CreationTime >= monthStart),
            NewUsersLastMonth = await _riders.CountAsync(x => x.CreationTime >= lastMonthStart && x.CreationTime < monthStart)
                + await _drivers.CountAsync(x => x.CreationTime >= lastMonthStart && x.CreationTime < monthStart),
            NewActiveDriversThisMonth = await _drivers.CountAsync(x => x.Status == AccountStatus.Active && x.CreationTime >= monthStart),
            NewActiveDriversLastMonth = await _drivers.CountAsync(x => x.Status == AccountStatus.Active && x.CreationTime >= lastMonthStart && x.CreationTime < monthStart),
            NewActiveRoutesThisMonth = await _routes.CountAsync(x => x.Status == RideRouteStatus.Active && x.CreationTime >= monthStart),
            NewActiveRoutesLastMonth = await _routes.CountAsync(x => x.Status == RideRouteStatus.Active && x.CreationTime >= lastMonthStart && x.CreationTime < monthStart)
        };
    }

    public async Task<RidesChartDto> GetRidesChartAsync(string? period)
    {
        var p = RideChartBuilder.Normalize(period);
        var now = Clock.Now;
        var start = RideChartBuilder.GetStart(p, now);
        var query = await _rides.GetQueryableAsync();
        var times = await AsyncExecuter.ToListAsync(query.Where(x => x.CreationTime >= start).Select(x => x.CreationTime));
        return RideChartBuilder.Build(p, now, times);
    }

    public async Task<DashboardHomeDto> GetHomeAsync()
    {
        var home = new DashboardHomeDto();

        var notificationQuery = await _notifications.GetQueryableAsync();
        var notifications = await AsyncExecuter.ToListAsync(notificationQuery
            .OrderByDescending(x => x.CreationTime)
            .Take(5));
        home.RecentActivity = notifications.Select(x => new RecentActivityDto
        {
            Time = x.CreationTime,
            Title = x.Title,
            Subtitle = x.Message,
            Link = x.TargetUrl,
            Icon = x.Type switch
            {
                NotificationType.DriverApplication => "bi bi-person-check",
                NotificationType.Complaint => "bi bi-exclamation-circle",
                NotificationType.RideCancelled => "bi bi-x-circle",
                NotificationType.Review => "bi bi-star",
                NotificationType.Route => "bi bi-geo-alt",
                NotificationType.UserBanned => "bi bi-slash-circle",
                _ => "bi bi-bell"
            }
        }).ToList();

        var now = Clock.Now;
        var monthStart = new DateTime(now.Year, now.Month, 1);
        var lastMonthStart = monthStart.AddMonths(-1);

        var rides = await _rides.GetQueryableAsync();

        var routeCounts = await AsyncExecuter.ToListAsync(rides
            .Where(x => x.RouteId != null)
            .GroupBy(x => x.RouteId!.Value)
            .Select(g => new
            {
                RouteId = g.Key,
                Count = g.Count(),
                ThisMonth = g.Count(r => r.CreationTime >= monthStart),
                LastMonth = g.Count(r => r.CreationTime >= lastMonthStart && r.CreationTime < monthStart)
            })
            .OrderByDescending(x => x.Count)
            .Take(5));
        var routeIds = routeCounts.Select(x => x.RouteId).ToList();
        var routes = await _routes.GetListAsync(x => routeIds.Contains(x.Id));
        home.TopRoutes = routeCounts.Select(x => new TopRouteDto
        {
            Id = x.RouteId,
            Name = routes.FirstOrDefault(r => r.Id == x.RouteId)?.Name ?? "-",
            Rides = x.Count,
            RidesThisMonth = x.ThisMonth,
            RidesLastMonth = x.LastMonth
        }).ToList();

        var driverCounts = await AsyncExecuter.ToListAsync(rides
            .Where(x => x.Status == RideStatus.Completed)
            .GroupBy(x => x.DriverUserId)
            .Select(g => new { UserId = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .Take(5));
        var userIds = driverCounts.Select(x => x.UserId).ToList();
        var users = await _users.GetListAsync(x => userIds.Contains(x.Id));
        var profiles = await _drivers.GetListAsync(x => userIds.Contains(x.UserId));
        home.TopDrivers = driverCounts.Select(x =>
        {
            var user = users.FirstOrDefault(u => u.Id == x.UserId);
            return new TopDriverDto
            {
                UserId = x.UserId,
                Name = user == null ? null : ($"{user.Name} {user.Surname}".Trim() is { Length: > 0 } n ? n : user.UserName),
                CompletedRides = x.Count,
                LicenseNumber = profiles.FirstOrDefault(p => p.UserId == x.UserId)?.LicenseNumber,
                Rating = profiles.FirstOrDefault(p => p.UserId == x.UserId)?.Rating
            };
        }).ToList();

        return home;
    }
}
