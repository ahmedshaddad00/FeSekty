using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using FeSekty.Dashboard;
using FeSekty.Universities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Volo.Abp;
using Volo.Abp.Caching;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Emailing;
using Volo.Abp.Identity;
using IdentityRole = Volo.Abp.Identity.IdentityRole;
using IdentityUser = Volo.Abp.Identity.IdentityUser;

namespace FeSekty.Mobile;

[AllowAnonymous]
public class MobileAuthAppService : MobileAppService, IMobileAuthAppService
{
    private static readonly TimeSpan ResetCodeLifetime = TimeSpan.FromMinutes(10);
    private const int MaxResetAttempts = 5;
    private const string WrongCodeMessage = "The code is wrong or has expired. Request a new code.";

    private readonly IdentityUserManager _userManager;
    private readonly IdentityRoleManager _roleManager;
    private readonly IRepository<RiderProfile, Guid> _riders;
    private readonly IRepository<University, Guid> _universities;
    private readonly IDistributedCache<PasswordResetCodeCacheItem> _resetCodes;
    private readonly IEmailSender _emailSender;
    private readonly IConfiguration _configuration;
    private readonly IOptions<IdentityOptions> _identityOptions;

    public MobileAuthAppService(
        IdentityUserManager userManager,
        IdentityRoleManager roleManager,
        IRepository<RiderProfile, Guid> riders,
        IRepository<University, Guid> universities,
        IDistributedCache<PasswordResetCodeCacheItem> resetCodes,
        IEmailSender emailSender,
        IConfiguration configuration,
        IOptions<IdentityOptions> identityOptions)
    {
        _userManager = userManager;
        _roleManager = roleManager;
        _riders = riders;
        _universities = universities;
        _resetCodes = resetCodes;
        _emailSender = emailSender;
        _configuration = configuration;
        _identityOptions = identityOptions;
    }

    public async Task<MobileUserDto> RegisterAsync(MobileRegisterInput input)
    {
        var email = NormalizeEmail(input.Email);
        var domain = EmailDomainOf(email);
        var university = (await _universities.GetListAsync(u => u.IsActive)).FirstOrDefault(u => u.Accepts(domain))
            ?? throw new UserFriendlyException("Use the e-mail of a supported university.");

        if (await _userManager.FindByEmailAsync(email) != null || await _userManager.FindByNameAsync(email) != null)
        {
            throw new UserFriendlyException("An account with this e-mail already exists. Sign in instead.");
        }

        var user = new IdentityUser(GuidGenerator.Create(), email, email, CurrentTenant.Id)
        {
            Name = input.FirstName.Trim(),
            Surname = input.LastName.Trim()
        };
        var phone = "+20" + input.Phone;
        user.SetPhoneNumber(phone, false);
        // Loads the password rules from the settings; without it the framework defaults apply.
        await _identityOptions.SetAsync();
        EnsureSucceeded(await _userManager.CreateAsync(user, input.Password));

        if (await _roleManager.FindByNameAsync(MobileConsts.EndUserRoleName) == null)
        {
            EnsureSucceeded(await _roleManager.CreateAsync(
                new IdentityRole(GuidGenerator.Create(), MobileConsts.EndUserRoleName, CurrentTenant.Id) { IsPublic = true }));
        }
        EnsureSucceeded(await _userManager.AddToRoleAsync(user, MobileConsts.EndUserRoleName));

        // Makes the new student visible on the dashboard "Riders" page.
        await _riders.InsertAsync(new RiderProfile(GuidGenerator.Create(), user.Id)
        {
            UniversityId = university.Id,
            University = university.Name,
            Phone = phone
        });

        return new MobileUserDto
        {
            Id = user.Id,
            UserName = user.UserName,
            Name = user.Name,
            Surname = user.Surname,
            Email = user.Email,
            Phone = phone,
            UniversityId = university.Id,
            UniversityName = university.Name,
            Roles = new[] { MobileConsts.EndUserRoleName }
        };
    }

    public async Task SendResetCodeAsync(ForgotPasswordInput input)
    {
        var email = NormalizeEmail(input.Email);
        var user = await _userManager.FindByEmailAsync(email);
        if (user == null)
        {
            // Same answer as for a known e-mail, so the endpoint does not reveal who has an account.
            Logger.LogInformation("Password reset requested for an unknown e-mail.");
            return;
        }

        var code = RandomNumberGenerator.GetInt32(0, 100_000).ToString("D5");
        await _resetCodes.SetAsync(CacheKey(email), new PasswordResetCodeCacheItem { CodeHash = Hash(email, code) },
            new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = ResetCodeLifetime });

        await _emailSender.SendAsync(email, "FeSekty password reset code",
            $"Your FeSekty code is {code}. It expires in {ResetCodeLifetime.TotalMinutes:0} minutes.", isBodyHtml: false);

        if (_configuration.GetValue<bool>("Mobile:Auth:LogResetCodes"))
        {
            // Development only (appsettings.Development.json): no SMTP server is set up locally.
            Logger.LogWarning("DEV ONLY - password reset code for {Email}: {Code}", email, code);
        }
    }

    public async Task VerifyResetCodeAsync(VerifyResetCodeInput input)
    {
        await CheckCodeAsync(NormalizeEmail(input.Email), input.Code);
    }

    public async Task ResetPasswordAsync(ResetPasswordInput input)
    {
        var email = NormalizeEmail(input.Email);
        await CheckCodeAsync(email, input.Code);

        var user = await _userManager.FindByEmailAsync(email) ?? throw new UserFriendlyException(WrongCodeMessage);
        // Loads the password rules from the settings; without it the framework defaults apply.
        await _identityOptions.SetAsync();
        var token = await _userManager.GeneratePasswordResetTokenAsync(user);
        EnsureSucceeded(await _userManager.ResetPasswordAsync(user, token, input.NewPassword));

        await _resetCodes.RemoveAsync(CacheKey(email));
    }

    private async Task CheckCodeAsync(string email, string code)
    {
        var key = CacheKey(email);
        var item = await _resetCodes.GetAsync(key);
        if (item == null)
        {
            throw new UserFriendlyException(WrongCodeMessage);
        }

        if (!CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(item.CodeHash), Encoding.UTF8.GetBytes(Hash(email, code))))
        {
            item.FailedAttempts++;
            if (item.FailedAttempts >= MaxResetAttempts)
            {
                await _resetCodes.RemoveAsync(key);
            }
            else
            {
                await _resetCodes.SetAsync(key, item, new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = ResetCodeLifetime });
            }
            throw new UserFriendlyException(WrongCodeMessage);
        }
    }

    private static string CacheKey(string email) => "reset:" + email;

    private static string Hash(string email, string code) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(email + ":" + code.Trim())));
}

[CacheName("FeSekty.Mobile.PasswordResetCode")]
public class PasswordResetCodeCacheItem
{
    public string CodeHash { get; set; } = string.Empty;
    public int FailedAttempts { get; set; }
}
