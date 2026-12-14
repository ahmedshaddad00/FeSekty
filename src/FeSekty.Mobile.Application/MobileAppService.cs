using System;
using System.Linq;
using FeSekty.Localization;
using Microsoft.AspNetCore.Identity;
using Volo.Abp;
using Volo.Abp.Application.Services;

namespace FeSekty.Mobile;

/// <summary>Base class of the mobile app services. Messages of <see cref="UserFriendlyException"/> are shown in the app as they are.</summary>
public abstract class MobileAppService : ApplicationService
{
    protected MobileAppService()
    {
        LocalizationResource = typeof(FeSektyResource);
    }

    protected static void EnsureSucceeded(IdentityResult result)
    {
        if (!result.Succeeded)
        {
            throw new UserFriendlyException(string.Join(" ", result.Errors.Select(e => e.Description)));
        }
    }

    protected static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    protected static string EmailDomainOf(string email)
    {
        var at = email.LastIndexOf('@');
        return at < 0 ? string.Empty : email[(at + 1)..];
    }

    protected static string DisplayName(string? name, string? surname, string fallback)
    {
        name = name?.Trim();
        surname = surname?.Trim();
        if (string.IsNullOrEmpty(name))
        {
            return fallback;
        }
        return string.IsNullOrEmpty(surname) ? name : $"{name} {char.ToUpperInvariant(surname[0])}.";
    }

    protected static string Initials(string? name, string? surname, string fallback)
    {
        var first = string.IsNullOrWhiteSpace(name) ? fallback : name.Trim();
        var initials = first[..1];
        if (!string.IsNullOrWhiteSpace(surname))
        {
            initials += surname.Trim()[..1];
        }
        return initials.ToUpperInvariant();
    }

    protected static string Lower<TEnum>(TEnum value) where TEnum : struct, Enum => value.ToString().ToLowerInvariant();
}
