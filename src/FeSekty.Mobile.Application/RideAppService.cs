using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using FeSekty.Dashboard;
using FeSekty.Rides;
using FeSekty.Universities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Configuration;
using Volo.Abp;
using Volo.Abp.Authorization;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Identity;
using Volo.Abp.Users;
using IdentityUser = Volo.Abp.Identity.IdentityUser;

namespace FeSekty.Mobile;

[Authorize]
public class RideAppService : MobileAppService, IRideAppService
{
    private const string CostNote =
        "Not a taxi fare. The driver pays a share too, so more riders means a lower share for everyone.";

    private static readonly CultureInfo En = CultureInfo.GetCultureInfo("en-US");

    private readonly IRepository<Ride, Guid> _rides;
    private readonly IRepository<RideJoinRequest, Guid> _requests;
    private readonly IRepository<University, Guid> _universities;
    private readonly IRepository<RiderProfile, Guid> _riders;
    private readonly IRepository<DriverProfile, Guid> _drivers;
    private readonly IRepository<DriverApplication, Guid> _applications;
    private readonly IIdentityUserRepository _users;
    private readonly AccountRestrictionManager _restrictions;
    private readonly IConfiguration _configuration;

    public RideAppService(
        IRepository<Ride, Guid> rides,
        IRepository<RideJoinRequest, Guid> requests,
        IRepository<University, Guid> universities,
        IRepository<RiderProfile, Guid> riders,
        IRepository<DriverProfile, Guid> drivers,
        IRepository<DriverApplication, Guid> applications,
        IIdentityUserRepository users,
        AccountRestrictionManager restrictions,
        IConfiguration configuration)
    {
        _rides = rides;
        _requests = requests;
        _universities = universities;
        _riders = riders;
        _drivers = drivers;
        _applications = applications;
        _users = users;
        _restrictions = restrictions;
        _configuration = configuration;
    }

    private DateOnly Today => DateOnly.FromDateTime(Clock.Now);

    public async Task<RidesResponse> GetListAsync(GetRidesInput input)
    {
        var me = CurrentUser.GetId();
        var university = await FindUniversityAsync(input.Destination)
                         ?? await FindUniversityOfUserAsync(me);

        var response = new RidesResponse
        {
            OriginArea = input.Origin,
            DestinationUniversity = university?.Name ?? input.Destination
        };
        if (university == null)
        {
            return response;
        }

        var today = Today;
        var drivers = await _drivers.GetQueryableAsync();
        var riders = await _riders.GetQueryableAsync();
        var query = (await _rides.WithDetailsAsync(r => r.Days))
            .Where(r => r.UniversityId == university.Id
                        && r.Status == RideStatus.Active
                        && r.SeatsTaken < r.Seats
                        && r.DriverUserId != me
                        && !drivers.Any(d => d.UserId == r.DriverUserId && d.Status != AccountStatus.Active)
                        && !riders.Any(p => p.UserId == r.DriverUserId && p.Status != AccountStatus.Active)
                        && r.Days.Any(d => d.Date >= today));
        if (!string.IsNullOrWhiteSpace(input.Origin))
        {
            var origin = input.Origin.Trim();
            query = query.Where(r => r.PickupPoint.Contains(origin));
        }

        var rides = await AsyncExecuter.ToListAsync(query.OrderBy(r => r.CreationTime).Take(50));
        response.Rides = await MapRidesAsync(rides, me);
        return response;
    }

    public async Task<RideCreatedDto> CreateAsync(CreateRideInput input)
    {
        var me = CurrentUser.GetId();
        var driver = await _drivers.FirstOrDefaultAsync(d => d.UserId == me);
        if (driver == null)
        {
            var application = await LatestApplicationAsync(me);
            throw new UserFriendlyException(application?.Status switch
            {
                DriverApplicationStatus.Pending => "Your car details are under review. You can publish rides after approval.",
                DriverApplicationStatus.Rejected => "Your car details were not approved. Update them and submit again.",
                _ => "Add your car details before publishing a ride."
            });
        }
        EnsureActive(driver);

        var universityId = (await _riders.FirstOrDefaultAsync(r => r.UserId == me))?.UniversityId
                           ?? throw new UserFriendlyException("Your account is not linked to a university.");

        var days = new List<(DateOnly Date, TimeOnly Time)>();
        foreach (var day in input.Days)
        {
            if (!DateOnly.TryParseExact(day.Date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
                || !TimeOnly.TryParseExact(day.PickupTime, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var time))
            {
                throw new UserFriendlyException($"Invalid day '{day.Date} {day.PickupTime}'. Use yyyy-MM-dd and HH:mm.");
            }
            if (date < Today)
            {
                throw new UserFriendlyException($"The day {day.Date} is in the past.");
            }
            days.Add((date, time));
        }

        var ride = new Ride(GuidGenerator.Create(), me, universityId, input.PickupPoint, input.Destination, input.Seats,
            _configuration.GetValue("Mobile:Rides:DefaultTotalTripCost", 200m),
            _configuration.GetValue("Mobile:Rides:Currency", "EGP")!);
        if (input.PickupLocation != null)
        {
            ride.SetPickupCoordinates(input.PickupLocation.Latitude, input.PickupLocation.Longitude);
        }
        if (input.DestinationLocation != null)
        {
            ride.SetDestinationCoordinates(input.DestinationLocation.Latitude, input.DestinationLocation.Longitude);
        }
        foreach (var (date, time) in days.OrderBy(d => d.Date))
        {
            ride.AddDay(GuidGenerator.Create(), date, time);
        }

        await _rides.InsertAsync(ride, autoSave: true);
        return new RideCreatedDto { Id = ride.Id };
    }

    public async Task<List<MyRideDto>> GetMineAsync()
    {
        var me = CurrentUser.GetId();
        var rides = await AsyncExecuter.ToListAsync((await _rides.WithDetailsAsync(r => r.Days))
            .Where(r => r.DriverUserId == me)
            .OrderByDescending(r => r.CreationTime));
        var rideIds = rides.Select(r => r.Id).ToList();
        var pending = (await _requests.GetListAsync(q => rideIds.Contains(q.RideId) && q.Status == RideJoinRequestStatus.Pending))
            .GroupBy(q => q.RideId).ToDictionary(g => g.Key, g => g.Count());

        return rides.Select(r => new MyRideDto
        {
            Id = r.Id,
            PickupPoint = r.PickupPoint,
            Destination = r.Destination,
            Seats = r.Seats,
            SeatsLeft = r.SeatsLeft,
            Status = Lower(r.Status),
            Days = r.Days.OrderBy(d => d.Date).Select(d => $"{d.Date:yyyy-MM-dd} {d.PickupTime:HH\\:mm}").ToList(),
            PendingRequests = pending.GetValueOrDefault(r.Id)
        }).ToList();
    }

    public async Task<JoinRequestDto> JoinAsync(Guid rideId)
    {
        var me = CurrentUser.GetId();
        var ride = await GetRideAsync(rideId);
        if (ride.DriverUserId == me)
        {
            throw new UserFriendlyException("You cannot join your own ride.");
        }
        if (ride.Status != RideStatus.Active || !ride.Days.Any(d => d.Date >= Today) || await IsRestrictedDriverAsync(ride.DriverUserId))
        {
            throw new UserFriendlyException("This ride is no longer available.");
        }
        if (ride.SeatsLeft <= 0)
        {
            throw new UserFriendlyException("This ride has no free seats.");
        }
        if (await _requests.AnyAsync(q => q.RideId == rideId && q.RiderUserId == me
                                          && (q.Status == RideJoinRequestStatus.Pending || q.Status == RideJoinRequestStatus.Accepted)))
        {
            throw new UserFriendlyException("You already asked to join this ride.");
        }

        var request = await _requests.InsertAsync(new RideJoinRequest(GuidGenerator.Create(), rideId, me), autoSave: true);
        return await MapRequestAsync(request);
    }

    public async Task<List<JoinRequestDto>> GetJoinRequestsAsync(Guid rideId)
    {
        var ride = await GetRideAsync(rideId);
        EnsureOwner(ride);

        var requests = (await _requests.GetListAsync(q => q.RideId == rideId)).OrderBy(q => q.CreationTime).ToList();
        var users = await UsersByIdAsync(requests.Select(q => q.RiderUserId));
        return requests.Select(q => ToDto(q, users.GetValueOrDefault(q.RiderUserId))).ToList();
    }

    public async Task<JoinRequestDto> AcceptJoinRequestAsync(Guid requestId)
    {
        var request = await _requests.GetAsync(requestId);
        var ride = await GetRideAsync(request.RideId);
        EnsureOwner(ride);
        EnsureActive(await _drivers.FirstOrDefaultAsync(d => d.UserId == ride.DriverUserId));
        if (await _restrictions.FindRestrictionMessageAsync(request.RiderUserId) != null)
        {
            throw new UserFriendlyException("This student can no longer join rides.");
        }

        request.Accept(ride, Clock.Now);
        await _rides.UpdateAsync(ride);
        await _requests.UpdateAsync(request, autoSave: true);
        return await MapRequestAsync(request);
    }

    public async Task<JoinRequestDto> RejectJoinRequestAsync(Guid requestId)
    {
        var request = await _requests.GetAsync(requestId);
        EnsureOwner(await GetRideAsync(request.RideId));

        request.Reject(Clock.Now);
        await _requests.UpdateAsync(request, autoSave: true);
        return await MapRequestAsync(request);
    }

    // ---------- helpers ----------

    private static void EnsureActive(DriverProfile? driver)
    {
        if (driver != null && driver.Status != AccountStatus.Active)
        {
            throw new UserFriendlyException("Your driver account is suspended.");
        }
    }

    private async Task<bool> IsRestrictedDriverAsync(Guid userId) =>
        await _drivers.AnyAsync(d => d.UserId == userId && d.Status != AccountStatus.Active)
        || await _restrictions.FindRestrictionMessageAsync(userId) != null;

    private async Task<Ride> GetRideAsync(Guid id)
    {
        var ride = await AsyncExecuter.FirstOrDefaultAsync((await _rides.WithDetailsAsync(r => r.Days)).Where(r => r.Id == id));
        return ride ?? throw new EntityNotFoundException(typeof(Ride), id);
    }

    private void EnsureOwner(Ride ride)
    {
        if (ride.DriverUserId != CurrentUser.GetId())
        {
            throw new AbpAuthorizationException("Only the driver of this ride can do this.");
        }
    }

    private async Task<DriverApplication?> LatestApplicationAsync(Guid userId) =>
        (await _applications.GetListAsync(a => a.UserId == userId)).OrderByDescending(a => a.CreationTime).FirstOrDefault();

    private async Task<University?> FindUniversityAsync(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }
        text = text.Trim();
        var all = await _universities.GetListAsync(u => u.IsActive);
        return all.FirstOrDefault(u => string.Equals(u.Name, text, StringComparison.OrdinalIgnoreCase)
                                       || string.Equals(u.Code, text, StringComparison.OrdinalIgnoreCase))
               ?? all.FirstOrDefault(u => text.Contains(u.Name, StringComparison.OrdinalIgnoreCase));
    }

    private async Task<University?> FindUniversityOfUserAsync(Guid userId)
    {
        var universityId = (await _riders.FirstOrDefaultAsync(r => r.UserId == userId))?.UniversityId;
        return universityId == null ? null : await _universities.FindAsync(universityId.Value);
    }

    private async Task<Dictionary<Guid, IdentityUser>> UsersByIdAsync(IEnumerable<Guid> ids)
    {
        var list = ids.Distinct().ToList();
        return list.Count == 0
            ? new Dictionary<Guid, IdentityUser>()
            : (await _users.GetListByIdsAsync(list)).ToDictionary(u => u.Id);
    }

    private async Task<List<RideDto>> MapRidesAsync(List<Ride> rides, Guid me)
    {
        var driverIds = rides.Select(r => r.DriverUserId).Distinct().ToList();
        var users = await UsersByIdAsync(driverIds);
        var profiles = (await _drivers.GetListAsync(d => driverIds.Contains(d.UserId))).ToDictionary(d => d.UserId);
        var rideCounts = (await _rides.GetListAsync(r => driverIds.Contains(r.DriverUserId)))
            .GroupBy(r => r.DriverUserId).ToDictionary(g => g.Key, g => g.Count());
        var rideIds = rides.Select(r => r.Id).ToList();
        var myRequests = (await _requests.GetListAsync(q => q.RiderUserId == me && rideIds.Contains(q.RideId)))
            .GroupBy(q => q.RideId)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(q => q.CreationTime).First().Status);
        var today = Today;

        return rides.Select(r =>
        {
            users.TryGetValue(r.DriverUserId, out var user);
            profiles.TryGetValue(r.DriverUserId, out var profile);
            var fallback = user?.UserName ?? "Driver";
            var upcoming = r.Days.Where(d => d.Date >= today).OrderBy(d => d.Date).ToList();
            var next = upcoming.First();
            var pickupTime = next.PickupTime.ToString("h:mm tt", En);

            // Driver + riders already accepted + the caller, never more than the car holds.
            var participants = Math.Min(r.SeatsTaken + 2, r.Seats + 1);
            var share = Math.Ceiling(r.TotalTripCost / participants);
            var riders = participants - 1;

            return new RideDto
            {
                Id = r.Id,
                DriverName = DisplayName(user?.Name, user?.Surname, fallback),
                DriverInitials = Initials(user?.Name, user?.Surname, fallback),
                Rating = profile?.Rating,
                RidesCount = rideCounts.GetValueOrDefault(r.DriverUserId),
                CarModel = profile?.VehicleModel,
                PlateNumber = string.IsNullOrEmpty(profile?.PlateNumber) ? null : profile.PlateNumber,
                PickupPoint = r.PickupPoint,
                PickupTime = pickupTime,
                TimeRange = $"{next.Date.ToString("ddd d MMM", En)}, {pickupTime}",
                DropoffPoint = r.Destination,
                Days = upcoming.Select(d => d.Date.ToString("ddd", En)).Distinct().ToList(),
                SeatsLeft = r.SeatsLeft,
                Currency = r.Currency,
                TotalTripCost = r.TotalTripCost,
                YourShare = share,
                ParticipantsCount = participants,
                SharedByText = riders == 1 ? "Shared by driver + 1 rider" : $"Shared by driver + {riders} riders",
                CostNote = CostNote,
                MyRequestStatus = myRequests.TryGetValue(r.Id, out var status) ? Lower(status) : null
            };
        }).ToList();
    }

    private async Task<JoinRequestDto> MapRequestAsync(RideJoinRequest request)
    {
        var users = await UsersByIdAsync(new[] { request.RiderUserId });
        return ToDto(request, users.GetValueOrDefault(request.RiderUserId));
    }

    private static JoinRequestDto ToDto(RideJoinRequest q, IdentityUser? user) => new()
    {
        Id = q.Id,
        RideId = q.RideId,
        RiderUserId = q.RiderUserId,
        RiderName = user == null ? null : $"{user.Name} {user.Surname}".Trim(),
        RiderEmail = user?.Email,
        Status = Lower(q.Status),
        CreationTime = q.CreationTime
    };
}
