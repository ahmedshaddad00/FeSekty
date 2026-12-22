using System;
using System.Linq;
using System.Threading.Tasks;
using FeSekty.Permissions;
using FeSekty.Reviews;
using FeSekty.Rides;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Identity;

namespace FeSekty.Dashboard;

[Authorize(FeSektyPermissions.Reports)]
public class ReportAppService : FeSektyAppService, IReportAppService
{
    private readonly IRepository<Ride, Guid> _rides;
    private readonly IRepository<Review, Guid> _reviews;
    private readonly IRepository<DriverProfile, Guid> _drivers;
    private readonly IRepository<IdentityUser, Guid> _users;

    public ReportAppService(IRepository<Ride, Guid> rides, IRepository<Review, Guid> reviews,
        IRepository<DriverProfile, Guid> drivers, IRepository<IdentityUser, Guid> users)
    {
        _rides = rides;
        _reviews = reviews;
        _drivers = drivers;
        _users = users;
    }

    public async Task<ReportDto> GetAsync(string? period)
    {
        var p = RideChartBuilder.Normalize(period);
        var now = Clock.Now;
        var start = RideChartBuilder.GetStart(p, now);
        var previousStart = RideChartBuilder.GetPreviousStart(p, now);

        var rideQuery = await _rides.GetQueryableAsync();
        var rides = await AsyncExecuter.ToListAsync(rideQuery
            .Where(x => x.CreationTime >= previousStart)
            .Select(x => new { x.CreationTime, x.Status, x.DriverUserId, x.TotalTripCost }));
        var previous = rides.Where(x => x.CreationTime < start).ToList();
        rides = rides.Where(x => x.CreationTime >= start).ToList();

        var reviewQuery = await _reviews.GetQueryableAsync();
        var stars = await AsyncExecuter.ToListAsync(reviewQuery
            .Where(x => x.CreationTime >= start)
            .Select(x => x.Stars));

        var completed = rides.Count(x => x.Status == RideStatus.Completed);
        var cancelled = rides.Count(x => x.Status == RideStatus.Cancelled);

        var previousCompleted = previous.Count(x => x.Status == RideStatus.Completed);
        var previousCancelled = previous.Count(x => x.Status == RideStatus.Cancelled);

        var driverCounts = rides
            .Where(x => x.Status == RideStatus.Completed)
            .GroupBy(x => x.DriverUserId)
            .Select(g => new { UserId = g.Key, Count = g.Count(), Earnings = g.Sum(x => x.TotalTripCost) })
            .OrderByDescending(x => x.Count)
            .Take(5)
            .ToList();
        var userIds = driverCounts.Select(x => x.UserId).ToList();
        var users = await _users.GetListAsync(x => userIds.Contains(x.Id));
        var profiles = await _drivers.GetListAsync(x => userIds.Contains(x.UserId));
        var topDrivers = driverCounts.Select(x =>
        {
            var user = users.FirstOrDefault(u => u.Id == x.UserId);
            var profile = profiles.FirstOrDefault(d => d.UserId == x.UserId);
            return new TopDriverDto
            {
                UserId = x.UserId,
                Name = user == null ? null : ($"{user.Name} {user.Surname}".Trim() is { Length: > 0 } n ? n : user.UserName),
                LicenseNumber = profile?.LicenseNumber,
                CompletedRides = x.Count,
                Earnings = x.Earnings,
                Rating = profile?.Rating
            };
        }).ToList();

        return new ReportDto
        {
            Period = p,
            TotalRides = rides.Count,
            CompletedRides = completed,
            CancelledRides = cancelled,
            CompletionRate = completed + cancelled == 0 ? 0 : Math.Round(100.0 * completed / (completed + cancelled), 1),
            AverageRating = stars.Count == 0 ? null : Math.Round(stars.Average(), 1),
            ReviewCount = stars.Count,
            Chart = RideChartBuilder.Build(p, now, rides.Select(x => x.CreationTime)),
            PreviousTotalRides = previous.Count,
            PreviousCompletionRate = previousCompleted + previousCancelled == 0 ? 0
                : Math.Round(100.0 * previousCompleted / (previousCompleted + previousCancelled), 1),
            TopDrivers = topDrivers
        };
    }
}
