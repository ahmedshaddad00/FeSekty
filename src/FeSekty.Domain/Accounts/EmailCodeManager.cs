using System;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using FeSekty.Localization;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Volo.Abp;
using Volo.Abp.Caching;
using Volo.Abp.DistributedLocking;
using Volo.Abp.Domain.Services;
using Volo.Abp.Emailing;

namespace FeSekty.Accounts;

/// <summary>Short e-mail codes used to confirm an e-mail address (sign-up and password reset).</summary>
public class EmailCodeManager : DomainService
{
    public const int CodeLength = 4;
    public const int ResendSeconds = 45;

    // A short code is only safe with few guesses per code and few codes per day.
    private const int MaxAttempts = 5;
    private const int MaxSendsPerDay = 5;
    private static readonly TimeSpan CodeLifetime = TimeSpan.FromMinutes(10);

    private readonly IDistributedCache<EmailCodeCacheItem> _cache;
    private readonly IEmailSender _emailSender;
    private readonly IAbpDistributedLock _lock;
    private readonly IConfiguration _configuration;
    private readonly IStringLocalizer<FeSektyResource> _l;

    public EmailCodeManager(
        IDistributedCache<EmailCodeCacheItem> cache,
        IEmailSender emailSender,
        IConfiguration configuration,
        IStringLocalizer<FeSektyResource> localizer,
        IAbpDistributedLock distributedLock)
    {
        _lock = distributedLock;
        _cache = cache;
        _emailSender = emailSender;
        _configuration = configuration;
        _l = localizer;
    }

    /// <param name="deliver">False keeps the same limits without sending, so unknown e-mails look like known ones.</param>
    public async Task SendAsync(string purpose, string email, bool deliver = true)
    {
        var key = Key(purpose, email);
        await using var handle = await LockAsync(key);
        var now = DateTime.UtcNow;
        var item = await _cache.GetAsync(key) ?? new EmailCodeCacheItem { WindowStart = now };

        if ((now - item.SentAt).TotalSeconds < ResendSeconds)
        {
            throw new UserFriendlyException(_l["CodeSentRecently", ResendSeconds]);
        }

        if (now - item.WindowStart >= TimeSpan.FromDays(1))
        {
            item.WindowStart = now;
            item.Sends = 0;
        }

        if (item.Sends >= MaxSendsPerDay)
        {
            throw new UserFriendlyException(_l["TooManyCodes"]);
        }

        var code = RandomNumberGenerator.GetInt32(0, (int)Math.Pow(10, CodeLength)).ToString("D" + CodeLength);
        item.CodeHash = deliver ? Hash(purpose, email, code) : string.Empty;
        item.FailedAttempts = 0;
        item.SentAt = now;
        item.ExpiresAt = now + CodeLifetime;
        item.Sends++;
        await SaveAsync(key, item);

        if (!deliver)
        {
            return;
        }

        await _emailSender.SendAsync(email, _l["CodeMailSubject"],
            _l["CodeMailBody", code, CodeLifetime.TotalMinutes], isBodyHtml: false);

        if (_configuration.GetValue<bool>("Auth:LogEmailCodes"))
        {
            // Development only (appsettings.Development.json): no SMTP server is set up locally.
            Logger.LogWarning("DEV ONLY - {Purpose} code for {Email}: {Code}", purpose, email, code);
        }
    }

    /// <summary>Throws when the code is wrong or expired. A correct code works once.</summary>
    public async Task ConsumeAsync(string purpose, string email, string? code)
    {
        var key = Key(purpose, email);
        // Without the lock, parallel guesses would all see the same attempt counter.
        await using var handle = await LockAsync(key);
        var item = await _cache.GetAsync(key);
        if (item == null || item.CodeHash.Length == 0 || item.ExpiresAt < DateTime.UtcNow || item.FailedAttempts >= MaxAttempts)
        {
            throw new UserFriendlyException(_l["WrongCode"]);
        }

        var given = Hash(purpose, email, (code ?? string.Empty).Trim());
        if (!CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(item.CodeHash), Encoding.UTF8.GetBytes(given)))
        {
            item.FailedAttempts++;
            await SaveAsync(key, item);
            throw new UserFriendlyException(_l["WrongCode"]);
        }

        // Kept (without the code) so the send limits still apply.
        item.CodeHash = string.Empty;
        await SaveAsync(key, item);
    }

    private async Task<IAbpDistributedLockHandle> LockAsync(string key) =>
        await _lock.TryAcquireAsync("EmailCode:" + key, TimeSpan.FromSeconds(10))
        ?? throw new UserFriendlyException(_l["TryAgain"]);

    private Task SaveAsync(string key, EmailCodeCacheItem item) =>
        _cache.SetAsync(key, item, new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromDays(1) });

    private static string Key(string purpose, string email) => purpose + ":" + email.Trim().ToLowerInvariant();

    private static string Hash(string purpose, string email, string code) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Key(purpose, email) + ":" + code)));
}

[CacheName("FeSekty.EmailCode")]
public class EmailCodeCacheItem
{
    public string CodeHash { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public DateTime SentAt { get; set; }
    public DateTime WindowStart { get; set; }
    public int Sends { get; set; }
    public int FailedAttempts { get; set; }
}
