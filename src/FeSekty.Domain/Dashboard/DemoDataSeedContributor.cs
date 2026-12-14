using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using FeSekty.Complaints;
using FeSekty.Notifications;
using FeSekty.Reviews;
using FeSekty.Rides;
using FeSekty.Universities;
using Volo.Abp;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Guids;
using Volo.Abp.Uow;
using IdentityUser = Volo.Abp.Identity.IdentityUser;
using IdentityUserManager = Volo.Abp.Identity.IdentityUserManager;

namespace FeSekty.Dashboard;

// Development demo data: one pending driver application, plus rides, join requests,
// complaints, reviews and notifications linked to existing users.
// Runs only when "DemoData:Seed" is true. Never enable it in production.
public class DemoDataSeedContributor : IDataSeedContributor, ITransientDependency
{
    private const string DriverUserName = "demo.driver";

    private readonly IConfiguration _configuration;
    private readonly IdentityUserManager _userManager;
    private readonly IRepository<DriverApplication, Guid> _applications;
    private readonly IRepository<RiderProfile, Guid> _riders;
    private readonly IGuidGenerator _guidGenerator;
    private readonly IRepository<IdentityUser, Guid> _users;
    private readonly IRepository<University, Guid> _universities;
    private readonly IRepository<RideRoute, Guid> _routes;
    private readonly IRepository<Ride, Guid> _rides;
    private readonly IRepository<RideJoinRequest, Guid> _joinRequests;
    private readonly IRepository<Complaint, Guid> _complaints;
    private readonly IRepository<Review, Guid> _reviews;
    private readonly IRepository<Notification, Guid> _notifications;

    public DemoDataSeedContributor(
        IConfiguration configuration,
        IdentityUserManager userManager,
        IRepository<DriverApplication, Guid> applications,
        IRepository<RiderProfile, Guid> riders,
        IGuidGenerator guidGenerator,
        IRepository<IdentityUser, Guid> users,
        IRepository<University, Guid> universities,
        IRepository<RideRoute, Guid> routes,
        IRepository<Ride, Guid> rides,
        IRepository<RideJoinRequest, Guid> joinRequests,
        IRepository<Complaint, Guid> complaints,
        IRepository<Review, Guid> reviews,
        IRepository<Notification, Guid> notifications)
    {
        _users = users;
        _universities = universities;
        _routes = routes;
        _rides = rides;
        _joinRequests = joinRequests;
        _complaints = complaints;
        _reviews = reviews;
        _notifications = notifications;
        _configuration = configuration;
        _userManager = userManager;
        _applications = applications;
        _riders = riders;
        _guidGenerator = guidGenerator;
    }

    [UnitOfWork]
    public virtual async Task SeedAsync(DataSeedContext context)
    {
        if (!string.Equals(_configuration["DemoData:Seed"], "true", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        if (await _userManager.FindByNameAsync(DriverUserName) == null)
        {
            await SeedDriverApplicationAsync(context);
        }

        await SeedRideActivityAsync();
    }

    private async Task SeedDriverApplicationAsync(DataSeedContext context)
    {
        // No password: the demo account cannot sign in.
        var user = new IdentityUser(_guidGenerator.Create(), DriverUserName, "demo.driver@example.test", context.TenantId)
        {
            Name = "Mona",
            Surname = "Adel"
        };
        Ensure(await _userManager.CreateAsync(user));

        await _riders.InsertAsync(new RiderProfile(_guidGenerator.Create(), user.Id));

        await _applications.InsertAsync(new DriverApplication(_guidGenerator.Create(), user.Id)
        {
            FullName = "Mona Adel",
            UniversityEmail = "demo.driver@uni.example.test",
            University = "Cairo University",
            Phone = "0100 000 0001",
            LicenseNumber = "48213",
            VehicleModel = "Toyota Corolla 2019",
            PlateNumber = "ABC 1234",
            Seats = 4
        });
    }

    private async Task SeedRideActivityAsync()
    {
        if (await _rides.GetCountAsync() > 0)
        {
            return;
        }

        var users = await _users.GetListAsync();
        var universities = await _universities.GetListAsync();
        if (users.Count == 0 || universities.Count == 0)
        {
            return;
        }

        var driver = users.FirstOrDefault(u => u.UserName == DriverUserName) ?? users[0];
        var riders = users.Where(u => u.Id != driver.Id).ToList();
        if (riders.Count == 0)
        {
            riders.Add(driver);
        }
        var routes = await _routes.GetListAsync();
        var today = DateOnly.FromDateTime(DateTime.Today);
        var now = DateTime.Now;

        var places = new (string Pickup, string Destination, decimal Cost)[]
        {
            ("Nasr City", "Main Campus Gate 1", 120m),
            ("Maadi", "Main Campus Gate 2", 150m),
            ("Heliopolis", "Engineering Building", 140m),
            ("Dokki", "Main Campus Gate 1", 90m),
            ("6th of October", "Medicine Faculty", 200m),
            ("Sheikh Zayed", "Main Campus Gate 3", 210m),
            ("Shubra", "Library", 100m),
            ("New Cairo", "Commerce Faculty", 180m)
        };
        // Final status per ride, in the same order as places.
        var statuses = new[]
        {
            RideStatus.Active, RideStatus.Active, RideStatus.Active, RideStatus.InProgress,
            RideStatus.Completed, RideStatus.Completed, RideStatus.Completed, RideStatus.Cancelled
        };

        var rides = new List<Ride>();
        for (var i = 0; i < places.Length; i++)
        {
            var university = universities[i % universities.Count];
            var ride = new Ride(_guidGenerator.Create(), driver.Id, university.Id, places[i].Pickup,
                places[i].Destination, 4, places[i].Cost, "EGP");
            if (routes.Count > 0 && i % 2 == 0)
            {
                ride.SetRoute(routes[i / 2 % routes.Count].Id);
            }
            var offset = statuses[i] == RideStatus.Completed ? -7 : 1;
            for (var d = 0; d < 2; d++)
            {
                ride.AddDay(_guidGenerator.Create(), today.AddDays(offset + i + d), new TimeOnly(7 + i % 3, 30));
            }
            rides.Add(ride);
        }

        // Join requests: decided while the rides are still active.
        var joinRequests = new List<RideJoinRequest>();
        for (var i = 0; i < 10; i++)
        {
            var ride = rides[i % rides.Count];
            var rider = riders[i % riders.Count];
            var request = new RideJoinRequest(_guidGenerator.Create(), ride.Id, rider.Id);
            if (i % 3 == 0)
            {
                request.Accept(ride, now);
            }
            else if (i % 3 == 1 && i > 4)
            {
                request.Reject(now);
            }
            joinRequests.Add(request);
        }

        for (var i = 0; i < rides.Count; i++)
        {
            switch (statuses[i])
            {
                case RideStatus.InProgress:
                    rides[i].Start();
                    break;
                case RideStatus.Completed:
                    rides[i].Complete();
                    break;
                case RideStatus.Cancelled:
                    rides[i].Cancel();
                    break;
            }
        }

        await _rides.InsertManyAsync(rides, autoSave: true);
        await _joinRequests.InsertManyAsync(joinRequests);

        var rider0 = riders[0];
        var rider1 = riders[1 % riders.Count];
        var admin = users.FirstOrDefault(u => u.UserName == "admin") ?? driver;
        var complaints = new List<Complaint>
        {
            new(_guidGenerator.Create(), rider0.Id, "Driver arrived late", "The driver arrived 25 minutes late.",
                ComplaintPriority.Medium, driver.Id, rides[4].Id),
            new(_guidGenerator.Create(), rider1.Id, "Unsafe driving", "Speeding on the ring road.",
                ComplaintPriority.High, driver.Id, rides[5].Id),
            new(_guidGenerator.Create(), rider0.Id, "SOS: car broke down", "Car stopped on the highway at night.",
                ComplaintPriority.High, driver.Id, rides[3].Id, isSos: true),
            new(_guidGenerator.Create(), driver.Id, "Rider did not show up", "Waited 15 minutes at the pickup point.",
                ComplaintPriority.Low, rider1.Id, rides[6].Id),
            new(_guidGenerator.Create(), rider1.Id, "Wrong pickup point", "Pickup pin was not where the driver stopped.",
                ComplaintPriority.Low, driver.Id, rides[0].Id),
            new(_guidGenerator.Create(), rider0.Id, "App payment question", "Trip cost split looked wrong.",
                ComplaintPriority.Medium)
        };
        complaints[1].StartReview();
        complaints[2].StartReview();
        complaints[3].Resolve(admin.Id, now, "Rider was warned.");
        complaints[5].Resolve(admin.Id, now, "Cost split explained to the rider.");
        await _complaints.InsertManyAsync(complaints);

        var comments = new[]
        {
            "Very punctual and polite.", "Clean car, smooth ride.", "Good, but a bit late.", "Excellent driver!",
            "Music was too loud.", "Rude and careless.", "Friendly rider, on time.", "Rider was late.",
            "Great company.", "Would ride again."
        };
        var stars = new[] { 5, 5, 4, 5, 3, 1, 5, 2, 4, 5 };
        var completed = rides.Where(r => r.Status == RideStatus.Completed).ToList();
        var reviews = new List<Review>();
        for (var i = 0; i < 10; i++)
        {
            var ride = completed[i % completed.Count];
            var rider = riders[i % riders.Count];
            var aboutRider = i is 6 or 7;
            var review = aboutRider
                ? new Review(_guidGenerator.Create(), ride.Id, driver.Id, rider.Id, ReviewTargetRole.Rider, stars[i], comments[i])
                : new Review(_guidGenerator.Create(), ride.Id, rider.Id, driver.Id, ReviewTargetRole.Driver, stars[i], comments[i]);
            if (stars[i] == 1)
            {
                review.Flag();
            }
            reviews.Add(review);
        }
        await _reviews.InsertManyAsync(reviews);

        var notifications = new List<Notification>
        {
            new(_guidGenerator.Create(), null, NotificationType.DriverApplication, "New driver application",
                "A new driver application is waiting for review.", "/DriverApplications"),
            new(_guidGenerator.Create(), null, NotificationType.Complaint, "SOS complaint",
                "A rider sent an SOS during a ride.", "/Complaints"),
            new(_guidGenerator.Create(), null, NotificationType.Complaint, "New complaint",
                "Unsafe driving was reported.", "/Complaints"),
            new(_guidGenerator.Create(), null, NotificationType.RideCancelled, "Ride cancelled",
                "A ride from New Cairo was cancelled.", "/Rides"),
            new(_guidGenerator.Create(), null, NotificationType.Review, "Low rating flagged",
                "A 1-star review was flagged.", "/Reviews"),
            new(_guidGenerator.Create(), null, NotificationType.Route, "Route updated",
                "A ride route was updated.", "/Routes"),
            new(_guidGenerator.Create(), null, NotificationType.UserBanned, "User banned",
                "A user was banned after repeated complaints.", "/Riders?status=1"),
            new(_guidGenerator.Create(), driver.Id, NotificationType.Review, "You got a new review",
                "A rider rated your ride 5 stars.", "/Reviews")
        };
        notifications[0].MarkAsRead(now);
        notifications[5].MarkAsRead(now);
        await _notifications.InsertManyAsync(notifications);
    }

    private static void Ensure(IdentityResult result)
    {
        if (!result.Succeeded)
        {
            throw new UserFriendlyException(string.Join(" ", result.Errors.Select(e => e.Description)));
        }
    }
}
