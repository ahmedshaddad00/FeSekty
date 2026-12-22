using System;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;
using FeSekty.Dashboard;
using FeSekty.Localization;
using FeSekty.Universities;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using Volo.Abp;
using Volo.Abp.Caching;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;
using Volo.Abp.Identity;
using Volo.Abp.Security.Encryption;
using IdentityRole = Volo.Abp.Identity.IdentityRole;
using IdentityUser = Volo.Abp.Identity.IdentityUser;

namespace FeSekty.Accounts;

/// <summary>Sign-up with a university e-mail and password reset, both confirmed by an e-mailed code.</summary>
public class AccountCodeFlowManager : DomainService
{
    public const string Register = "register";
    public const string Reset = "reset";

    private const string StudentRoleName = "AppUser";
    private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(30);

    private readonly EmailCodeManager _codes;
    private readonly IdentityUserManager _userManager;
    private readonly IdentityRoleManager _roleManager;
    private readonly IRepository<University, Guid> _universities;
    private readonly IRepository<RiderProfile, Guid> _riders;
    private readonly IDistributedCache<PendingSignUpCacheItem> _pending;
    private readonly IDistributedCache<ResetTicketCacheItem> _tickets;
    private readonly IStringEncryptionService _encryption;
    private readonly IStringLocalizer<FeSektyResource> _l;
    private readonly IOptions<IdentityOptions> _identityOptions;

    public AccountCodeFlowManager(
        EmailCodeManager codes,
        IdentityUserManager userManager,
        IdentityRoleManager roleManager,
        IRepository<University, Guid> universities,
        IRepository<RiderProfile, Guid> riders,
        IDistributedCache<PendingSignUpCacheItem> pending,
        IDistributedCache<ResetTicketCacheItem> tickets,
        IStringEncryptionService encryption,
        IStringLocalizer<FeSektyResource> localizer,
        IOptions<IdentityOptions> identityOptions)
    {
        _codes = codes;
        _userManager = userManager;
        _roleManager = roleManager;
        _universities = universities;
        _riders = riders;
        _pending = pending;
        _tickets = tickets;
        _encryption = encryption;
        _l = localizer;
        _identityOptions = identityOptions;
    }

    public async Task StartSignUpAsync(string fullName, string email, string phone, string password)
    {
        email = Normalize(email);
        await GetUniversityAsync(email);
        await EnsureNewEmailAsync(email);

        var user = new IdentityUser(GuidGenerator.Create(), email, email, CurrentTenant.Id);
        // Loads the password rules from the settings; without it the framework defaults apply.
        await _identityOptions.SetAsync();
        foreach (var validator in _userManager.PasswordValidators)
        {
            EnsureSucceeded(await validator.ValidateAsync(_userManager, user, password));
        }

        await _codes.SendAsync(Register, email);

        await _pending.SetAsync(email, new PendingSignUpCacheItem
        {
            FullName = fullName.Trim(),
            Phone = phone.Trim(),
            EncryptedPassword = _encryption.Encrypt(password)!
        }, new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = Lifetime });
    }

    public async Task ResendAsync(string purpose, string email)
    {
        email = Normalize(email);
        var deliver = purpose == Register
            ? await _pending.GetAsync(email) != null
            : await _userManager.FindByEmailAsync(email) != null;
        await _codes.SendAsync(purpose, email, deliver);
    }

    public async Task CompleteSignUpAsync(string email, string code)
    {
        email = Normalize(email);
        await _codes.ConsumeAsync(Register, email, code);

        var pending = await _pending.GetAsync(email) ?? throw new UserFriendlyException(_l["WrongCode"]);
        var university = await GetUniversityAsync(email);
        await EnsureNewEmailAsync(email);

        var names = pending.FullName.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
        var user = new IdentityUser(GuidGenerator.Create(), email, email, CurrentTenant.Id)
        {
            Name = names.ElementAtOrDefault(0),
            Surname = names.ElementAtOrDefault(1)
        };
        user.SetPhoneNumber(pending.Phone, false);
        user.SetEmailConfirmed(true);
        await _identityOptions.SetAsync();
        EnsureSucceeded(await _userManager.CreateAsync(user, _encryption.Decrypt(pending.EncryptedPassword)!));

        if (await _roleManager.FindByNameAsync(StudentRoleName) == null)
        {
            EnsureSucceeded(await _roleManager.CreateAsync(
                new IdentityRole(GuidGenerator.Create(), StudentRoleName, CurrentTenant.Id) { IsPublic = true }));
        }
        EnsureSucceeded(await _userManager.AddToRoleAsync(user, StudentRoleName));

        // A new student starts as a rider. Driving needs a separate application approved by an admin.
        await _riders.InsertAsync(new RiderProfile(GuidGenerator.Create(), user.Id)
        {
            UniversityId = university.Id,
            University = university.Name,
            Phone = pending.Phone
        });

        await _pending.RemoveAsync(email);
    }

    public async Task StartResetAsync(string email)
    {
        email = Normalize(email);
        // Same behaviour for unknown e-mails, so the page does not reveal who has an account.
        await _codes.SendAsync(Reset, email, await _userManager.FindByEmailAsync(email) != null);
    }

    /// <returns>A one-time ticket that allows setting a new password.</returns>
    public async Task<string> VerifyResetAsync(string email, string code)
    {
        email = Normalize(email);
        await _codes.ConsumeAsync(Reset, email, code);

        var ticket = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        await _tickets.SetAsync(ticket, new ResetTicketCacheItem { Email = email },
            new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10) });
        return ticket;
    }

    public async Task ChangePasswordAsync(string ticket, string newPassword)
    {
        var item = await _tickets.GetAsync(ticket) ?? throw new UserFriendlyException(_l["ResetExpired"]);
        var user = await _userManager.FindByEmailAsync(item.Email) ?? throw new UserFriendlyException(_l["ResetExpired"]);

        // Loads the password rules from the settings; without it the framework defaults apply.
        await _identityOptions.SetAsync();
        var token = await _userManager.GeneratePasswordResetTokenAsync(user);
        EnsureSucceeded(await _userManager.ResetPasswordAsync(user, token, newPassword));

        await _tickets.RemoveAsync(ticket);
    }

    private async Task<University> GetUniversityAsync(string email)
    {
        var domain = email[(email.LastIndexOf('@') + 1)..];
        return (await _universities.GetListAsync(u => u.IsActive)).FirstOrDefault(u => u.Accepts(domain))
            ?? throw new UserFriendlyException(_l["UseUniversityEmail"]);
    }

    private async Task EnsureNewEmailAsync(string email)
    {
        if (await _userManager.FindByEmailAsync(email) != null || await _userManager.FindByNameAsync(email) != null)
        {
            throw new UserFriendlyException(_l["EmailAlreadyRegistered"]);
        }
    }

    private static string Normalize(string email) => email.Trim().ToLowerInvariant();

    private static void EnsureSucceeded(IdentityResult result)
    {
        if (!result.Succeeded)
        {
            throw new UserFriendlyException(string.Join(" ", result.Errors.Select(e => e.Description)));
        }
    }
}

[CacheName("FeSekty.PendingSignUp")]
public class PendingSignUpCacheItem
{
    public string FullName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string EncryptedPassword { get; set; } = string.Empty;
}

[CacheName("FeSekty.ResetTicket")]
public class ResetTicketCacheItem
{
    public string Email { get; set; } = string.Empty;
}
