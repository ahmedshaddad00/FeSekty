using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading.Tasks;
using FeSekty.Dashboard;
using FeSekty.Rides;
using FeSekty.Universities;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OpenIddict.Abstractions;
using Shouldly;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Identity;
using Volo.Abp.Uow;
using Xunit;
using static OpenIddict.Abstractions.OpenIddictConstants;
using IdentityUser = Volo.Abp.Identity.IdentityUser;

namespace FeSekty.Mobile;

/// <summary>Accounts restricted in the admin portal and sessions ended by a password change, seen through the HTTP endpoints of the app.</summary>
[Collection(FeSektyTestConsts.CollectionDefinitionName)]
public class MobileSessionTests : FeSektyWebTestBase
{
    private const string ClientId = "MobileSessionTests";
    private const string Password = "Secret123";
    private const string ApiScope = "FeSekty";
    private const string Api = "/api/mobile/v1";

    public MobileSessionTests()
    {
        // The token endpoint refuses plain HTTP.
        Client.BaseAddress = new Uri("https://localhost");
    }

    [Theory]
    [InlineData(AccountStatus.Banned, "Your account is banned.")]
    [InlineData(AccountStatus.Blocked, "Your account is blocked.")]
    [InlineData(AccountStatus.Suspended, "Your account is suspended.")]
    public async Task Restricted_Rider_Is_Locked_Out_Until_Activated(AccountStatus status, string message)
    {
        var rider = await CreateUserAsync();
        var token = await SignInAsync(rider.Email);
        (await SendAsync(HttpMethod.Get, "/profile/me", token.Access)).Status.ShouldBe(HttpStatusCode.OK);

        await UpdateRiderAsync(rider.Id, r => Restrict(r, status));

        var signIn = await RequestTokenAsync(PasswordGrant(rider.Email, Password));
        signIn.Status.ShouldBe(HttpStatusCode.BadRequest);
        signIn.Body.GetProperty("error").GetString().ShouldBe(Errors.InvalidGrant);
        signIn.Body.GetProperty("error_description").GetString().ShouldBe(message);

        var refresh = await RequestTokenAsync(RefreshGrant(token.Refresh));
        refresh.Status.ShouldBe(HttpStatusCode.BadRequest);
        refresh.Body.GetProperty("error").GetString().ShouldBe(Errors.InvalidGrant);

        foreach (var (method, path) in new[]
                 {
                     (HttpMethod.Get, "/profile/me"), (HttpMethod.Get, "/rides"),
                     (HttpMethod.Post, $"/rides/{Guid.NewGuid()}/join"), (HttpMethod.Get, "/driver/car")
                 })
        {
            var response = await SendAsync(method, path, token.Access);
            response.Status.ShouldBe(HttpStatusCode.Forbidden, path);
            response.Body.GetProperty("error").GetProperty("code").GetString().ShouldBe("FeSekty:AccountRestricted");
            response.Body.GetProperty("error").GetProperty("message").GetString().ShouldBe(message);
        }
        (await SendAsync(HttpMethod.Get, "/universities", token.Access)).Status.ShouldBe(HttpStatusCode.OK);

        await UpdateRiderAsync(rider.Id, r => r.Activate());

        (await SendAsync(HttpMethod.Get, "/profile/me", token.Access)).Status.ShouldBe(HttpStatusCode.OK);
        (await RequestTokenAsync(RefreshGrant(token.Refresh))).Status.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Wrong_Password_Does_Not_Reveal_The_Restriction()
    {
        var rider = await CreateUserAsync();
        await UpdateRiderAsync(rider.Id, r => r.Ban("abuse"));

        var response = await RequestTokenAsync(PasswordGrant(rider.Email, "Wrong1234"));

        response.Status.ShouldBe(HttpStatusCode.BadRequest);
        response.Body.GetProperty("error").GetString().ShouldBe(Errors.InvalidGrant);
        response.Body.GetProperty("error_description").GetString()!.ShouldNotContain("banned");
    }

    [Fact]
    public async Task Rides_Of_A_Suspended_Driver_Are_Hidden_And_Closed()
    {
        var driver = await CreateUserAsync(isDriver: true);
        var rider = await CreateUserAsync();
        var late = await CreateUserAsync();
        var rideId = await CreateRideAsync(driver.Id);
        var driverToken = (await SignInAsync(driver.Email)).Access;
        var riderToken = (await SignInAsync(rider.Email)).Access;
        var lateToken = (await SignInAsync(late.Email)).Access;

        (await RideIdsAsync(lateToken)).ShouldContain(rideId);
        var request = await SendAsync(HttpMethod.Post, $"/rides/{rideId}/join", riderToken);
        request.Status.ShouldBe(HttpStatusCode.OK);
        var accept = $"/join-requests/{request.Body.GetProperty("id").GetGuid()}/accept";

        await UpdateDriverAsync(driver.Id, d => d.Suspend("late"));

        (await RideIdsAsync(lateToken)).ShouldNotContain(rideId);
        (await SendAsync(HttpMethod.Post, $"/rides/{rideId}/join", lateToken)).Status.ShouldBe(HttpStatusCode.Forbidden);
        (await SendAsync(HttpMethod.Post, accept, driverToken)).Status.ShouldBe(HttpStatusCode.Forbidden);
        // Suspension of the driver profile leaves the account usable as a rider.
        (await SendAsync(HttpMethod.Get, "/profile/me", driverToken)).Status.ShouldBe(HttpStatusCode.OK);

        await UpdateDriverAsync(driver.Id, d => d.Ban("unsafe"));
        (await SendAsync(HttpMethod.Get, "/profile/me", driverToken)).Status.ShouldBe(HttpStatusCode.Forbidden);

        await UpdateDriverAsync(driver.Id, d => d.Activate());
        await UpdateRiderAsync(rider.Id, r => r.Ban("abuse"));
        (await SendAsync(HttpMethod.Post, accept, driverToken)).Status.ShouldBe(HttpStatusCode.Forbidden);

        await UpdateRiderAsync(rider.Id, r => r.Activate());
        (await SendAsync(HttpMethod.Post, accept, driverToken)).Status.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Changing_The_Password_Ends_Older_Sessions()
    {
        var user = await CreateUserAsync();
        var phone = await SignInAsync(user.Email);
        var refreshed = await RequestTokenAsync(RefreshGrant(phone.Refresh));
        refreshed.Status.ShouldBe(HttpStatusCode.OK);
        var secondRefresh = refreshed.Body.GetProperty("refresh_token").GetString()!;
        var other = await SignInAsync(user.Email);

        const string newPassword = "Changed456";
        using (var scope = ServiceProvider.CreateScope())
        using (var uow = scope.ServiceProvider.GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true))
        {
            await scope.ServiceProvider.GetRequiredService<IOptions<IdentityOptions>>().SetAsync();
            var manager = scope.ServiceProvider.GetRequiredService<IdentityUserManager>();
            var entity = await manager.GetByIdAsync(user.Id);
            var result = await manager.ResetPasswordAsync(entity, await manager.GeneratePasswordResetTokenAsync(entity), newPassword);
            result.Succeeded.ShouldBeTrue(result.ToString());
            await uow.CompleteAsync();
        }

        foreach (var token in new[] { secondRefresh, other.Refresh })
        {
            var response = await RequestTokenAsync(RefreshGrant(token));
            response.Status.ShouldBe(HttpStatusCode.BadRequest);
            response.Body.GetProperty("error").GetString().ShouldBe(Errors.InvalidGrant);
        }

        var signIn = await RequestTokenAsync(PasswordGrant(user.Email, newPassword));
        signIn.Status.ShouldBe(HttpStatusCode.OK);
        (await RequestTokenAsync(RefreshGrant(signIn.Body.GetProperty("refresh_token").GetString()!))).Status.ShouldBe(HttpStatusCode.OK);
    }

    // ---------- helpers ----------

    private static void Restrict(RiderProfile rider, AccountStatus status)
    {
        switch (status)
        {
            case AccountStatus.Banned: rider.Ban("reason"); break;
            case AccountStatus.Blocked: rider.Block("reason"); break;
            default: rider.Suspend("reason"); break;
        }
    }

    private async Task<(Guid Id, string Email)> CreateUserAsync(bool isDriver = false)
    {
        using var scope = ServiceProvider.CreateScope();
        var services = scope.ServiceProvider;
        var email = $"u{Guid.NewGuid():N}@restricted.test";
        var user = new IdentityUser(Guid.NewGuid(), email, email);
        await services.GetRequiredService<IOptions<IdentityOptions>>().SetAsync();
        var result = await services.GetRequiredService<IdentityUserManager>().CreateAsync(user, Password);
        result.Succeeded.ShouldBeTrue(result.ToString());
        await services.GetRequiredService<IRepository<RiderProfile, Guid>>().InsertAsync(
            new RiderProfile(Guid.NewGuid(), user.Id) { UniversityId = await UniversityIdAsync(services) });
        if (isDriver)
        {
            await services.GetRequiredService<IRepository<DriverProfile, Guid>>().InsertAsync(new DriverProfile(Guid.NewGuid(), user.Id));
        }
        return (user.Id, email);
    }

    private static async Task<Guid> UniversityIdAsync(IServiceProvider services) =>
        (await services.GetRequiredService<IRepository<University, Guid>>().GetListAsync()).First(u => u.IsActive).Id;

    private async Task<Guid> CreateRideAsync(Guid driverUserId)
    {
        using var scope = ServiceProvider.CreateScope();
        var ride = new Ride(Guid.NewGuid(), driverUserId, await UniversityIdAsync(scope.ServiceProvider), "Nasr City", "Campus", 2, 200m, "EGP");
        ride.AddDay(Guid.NewGuid(), DateOnly.FromDateTime(DateTime.Now.AddDays(3)), new TimeOnly(8, 0));
        await scope.ServiceProvider.GetRequiredService<IRepository<Ride, Guid>>().InsertAsync(ride);
        return ride.Id;
    }

    private async Task UpdateRiderAsync(Guid userId, Action<RiderProfile> change)
    {
        using var scope = ServiceProvider.CreateScope();
        var riders = scope.ServiceProvider.GetRequiredService<IRepository<RiderProfile, Guid>>();
        var rider = await riders.GetAsync(r => r.UserId == userId);
        change(rider);
        await riders.UpdateAsync(rider);
    }

    private async Task UpdateDriverAsync(Guid userId, Action<DriverProfile> change)
    {
        using var scope = ServiceProvider.CreateScope();
        var drivers = scope.ServiceProvider.GetRequiredService<IRepository<DriverProfile, Guid>>();
        var driver = await drivers.GetAsync(d => d.UserId == userId);
        change(driver);
        await drivers.UpdateAsync(driver);
    }

    private static Dictionary<string, string> PasswordGrant(string email, string password) => new()
    {
        ["grant_type"] = GrantTypes.Password, ["username"] = email, ["password"] = password, ["scope"] = $"{Scopes.OfflineAccess} {ApiScope}"
    };

    private static Dictionary<string, string> RefreshGrant(string token) => new()
    {
        ["grant_type"] = GrantTypes.RefreshToken, ["refresh_token"] = token
    };

    private async Task<(string Access, string Refresh)> SignInAsync(string email)
    {
        var response = await RequestTokenAsync(PasswordGrant(email, Password));
        response.Status.ShouldBe(HttpStatusCode.OK, response.Body.ToString());
        return (response.Body.GetProperty("access_token").GetString()!, response.Body.GetProperty("refresh_token").GetString()!);
    }

    private async Task<(HttpStatusCode Status, JsonElement Body)> RequestTokenAsync(Dictionary<string, string> form)
    {
        await EnsureClientAsync();
        form["client_id"] = ClientId;
        return await ReadAsync(await Client.PostAsync("/connect/token", new FormUrlEncodedContent(form)));
    }

    private async Task EnsureClientAsync()
    {
        using var scope = ServiceProvider.CreateScope();
        var scopes = scope.ServiceProvider.GetRequiredService<IOpenIddictScopeManager>();
        if (await scopes.FindByNameAsync(ApiScope) == null)
        {
            await scopes.CreateAsync(new OpenIddictScopeDescriptor { Name = ApiScope, Resources = { ApiScope } });
        }
        var applications = scope.ServiceProvider.GetRequiredService<IOpenIddictApplicationManager>();
        if (await applications.FindByClientIdAsync(ClientId) == null)
        {
            await applications.CreateAsync(new OpenIddictApplicationDescriptor
            {
                ClientId = ClientId,
                ClientType = ClientTypes.Public,
                Permissions =
                {
                    OpenIddictConstants.Permissions.Endpoints.Token, OpenIddictConstants.Permissions.GrantTypes.Password, OpenIddictConstants.Permissions.GrantTypes.RefreshToken,
                    OpenIddictConstants.Permissions.Prefixes.Scope + ApiScope
                }
            });
        }
    }

    private async Task<List<Guid>> RideIdsAsync(string token) =>
        (await SendAsync(HttpMethod.Get, "/rides", token)).Body.GetProperty("rides").EnumerateArray()
        .Select(r => r.GetProperty("id").GetGuid()).ToList();

    private async Task<(HttpStatusCode Status, JsonElement Body)> SendAsync(HttpMethod method, string path, string token)
    {
        var request = new HttpRequestMessage(method, Api + path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Headers.Accept.ParseAdd("application/json");
        return await ReadAsync(await Client.SendAsync(request));
    }

    private static async Task<(HttpStatusCode, JsonElement)> ReadAsync(HttpResponseMessage response)
    {
        var text = await response.Content.ReadAsStringAsync();
        ((int)response.StatusCode).ShouldBeLessThan(500, text);
        return (response.StatusCode, text.StartsWith('{') ? JsonDocument.Parse(text).RootElement : default);
    }
}
