using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Volo.Abp;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Guids;
using Volo.Abp.Uow;
using IdentityUser = Volo.Abp.Identity.IdentityUser;
using IdentityUserManager = Volo.Abp.Identity.IdentityUserManager;

namespace FeSekty.Dashboard;

// Development demo data: one pending driver application.
// Runs only when "DemoData:Seed" is true. Never enable it in production.
public class DemoDataSeedContributor : IDataSeedContributor, ITransientDependency
{
    private const string DriverUserName = "demo.driver";

    private readonly IConfiguration _configuration;
    private readonly IdentityUserManager _userManager;
    private readonly IRepository<DriverApplication, Guid> _applications;
    private readonly IRepository<RiderProfile, Guid> _riders;
    private readonly IGuidGenerator _guidGenerator;

    public DemoDataSeedContributor(
        IConfiguration configuration,
        IdentityUserManager userManager,
        IRepository<DriverApplication, Guid> applications,
        IRepository<RiderProfile, Guid> riders,
        IGuidGenerator guidGenerator)
    {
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

        if (await _userManager.FindByNameAsync(DriverUserName) != null)
        {
            return;
        }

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

    private static void Ensure(IdentityResult result)
    {
        if (!result.Succeeded)
        {
            throw new UserFriendlyException(string.Join(" ", result.Errors.Select(e => e.Description)));
        }
    }
}
