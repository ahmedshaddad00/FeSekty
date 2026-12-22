using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Shouldly;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Identity;
using Volo.Abp.Modularity;
using Volo.Abp.Validation;
using Xunit;
using IdentityUser = Volo.Abp.Identity.IdentityUser;

namespace FeSekty.Dashboard;

public abstract class AccountStatusTests<TStartupModule> : FeSektyApplicationTestBase<TStartupModule>
    where TStartupModule : IAbpModule
{
    private readonly IRiderAppService _riderService;
    private readonly IDriverAppService _driverService;
    private readonly IDriverApplicationAppService _applicationService;
    private readonly IRepository<RiderProfile, Guid> _riders;
    private readonly IRepository<DriverProfile, Guid> _drivers;
    private readonly IRepository<DriverApplication, Guid> _applications;
    private readonly IRepository<IdentityUser, Guid> _users;
    private readonly IdentityUserManager _userManager;

    protected AccountStatusTests()
    {
        _riderService = GetRequiredService<IRiderAppService>();
        _driverService = GetRequiredService<IDriverAppService>();
        _applicationService = GetRequiredService<IDriverApplicationAppService>();
        _riders = GetRequiredService<IRepository<RiderProfile, Guid>>();
        _drivers = GetRequiredService<IRepository<DriverProfile, Guid>>();
        _applications = GetRequiredService<IRepository<DriverApplication, Guid>>();
        _users = GetRequiredService<IRepository<IdentityUser, Guid>>();
        _userManager = GetRequiredService<IdentityUserManager>();
    }

    [Fact]
    public async Task Rider_Can_Be_Blocked_Suspended_Banned_And_Activated()
    {
        var id = (await _riders.InsertAsync(new RiderProfile(Guid.NewGuid(), await CreateUserAsync("rider.states")))).Id;
        var reason = new ReasonInput { Reason = "abuse report" };

        await _riderService.BlockAsync(id, reason);
        (await _riders.GetAsync(id)).Status.ShouldBe(AccountStatus.Blocked);
        (await _riderService.GetListAsync(new RiderListInput { Status = AccountStatus.Blocked })).TotalCount.ShouldBe(1);

        await _riderService.SuspendAsync(id, reason);
        (await _riders.GetAsync(id)).Status.ShouldBe(AccountStatus.Suspended);

        await _riderService.BanAsync(id, reason);
        var banned = await _riders.GetAsync(id);
        banned.Status.ShouldBe(AccountStatus.Banned);
        banned.BanReason.ShouldBe("abuse report");

        await _riderService.ActivateAsync(id);
        (await _riders.GetAsync(id)).Status.ShouldBe(AccountStatus.Active);
    }

    [Fact]
    public async Task Restricting_A_Rider_Needs_A_Reason()
    {
        var id = (await _riders.InsertAsync(new RiderProfile(Guid.NewGuid(), await CreateUserAsync("rider.noreason")))).Id;

        await Should.ThrowAsync<AbpValidationException>(() => _riderService.SuspendAsync(id, new ReasonInput { Reason = "" }));
    }

    [Fact]
    public async Task Driver_List_Ends_With_Pending_Applicants_Across_Pages()
    {
        for (var i = 0; i < 3; i++)
        {
            await _drivers.InsertAsync(new DriverProfile(Guid.NewGuid(), await CreateUserAsync("driver.list" + i)));
        }
        for (var i = 0; i < 2; i++)
        {
            await CreateApplicationAsync("applicant.list" + i);
        }

        var first = await _driverService.GetListAsync(new DriverListInput { MaxResultCount = 2 });
        var second = await _driverService.GetListAsync(new DriverListInput { SkipCount = 2, MaxResultCount = 2 });
        var third = await _driverService.GetListAsync(new DriverListInput { SkipCount = 4, MaxResultCount = 2 });

        first.TotalCount.ShouldBe(5);
        first.Items.Concat(second.Items).Concat(third.Items).Select(x => x.IsApplicant)
            .ShouldBe(new[] { false, false, false, true, true });

        var pending = await _driverService.GetListAsync(new DriverListInput { PendingOnly = true });
        pending.TotalCount.ShouldBe(2);
        pending.Items.ShouldAllBe(x => x.IsApplicant);
    }

    [Fact]
    public async Task Banning_An_Applicant_Rejects_The_Application_And_Bans_The_Rider()
    {
        var application = await CreateApplicationAsync("applicant.ban");
        var rider = await _riders.InsertAsync(new RiderProfile(Guid.NewGuid(), application.UserId));

        await _applicationService.BanAsync(application.Id, new ReasonInput { Reason = "fake license" });

        (await _applications.GetAsync(application.Id)).Status.ShouldBe(DriverApplicationStatus.Rejected);
        (await _riders.GetAsync(rider.Id)).Status.ShouldBe(AccountStatus.Banned);
    }

    [Theory]
    [InlineData("Abcdefg1", true)]
    [InlineData("abcdefg1", false)]
    [InlineData("Abcdefgh", false)]
    [InlineData("Abcde1", false)]
    public async Task Password_Needs_Eight_Characters_An_Uppercase_Letter_And_A_Number(string password, bool valid)
    {
        var user = new IdentityUser(Guid.NewGuid(), "password.user", "password.user@example.test");
        var result = await WithUnitOfWorkAsync(async () =>
        {
            await GetRequiredService<IOptions<IdentityOptions>>().SetAsync();
            return await _userManager.CreateAsync(user, password);
        });
        result.Succeeded.ShouldBe(valid, string.Join(" ", result.Errors.Select(e => e.Description)));
    }

    private async Task<Guid> CreateUserAsync(string name)
    {
        var user = new IdentityUser(Guid.NewGuid(), name, name + "@example.test");
        await _users.InsertAsync(user);
        return user.Id;
    }

    private async Task<DriverApplication> CreateApplicationAsync(string name)
    {
        return await _applications.InsertAsync(new DriverApplication(Guid.NewGuid(), await CreateUserAsync(name))
        {
            FullName = name,
            UniversityEmail = name + "@example.test",
            University = "Cairo University"
        });
    }
}
