using System;
using FeSekty.Dashboard;
using FeSekty.Rides;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;

namespace FeSekty.Universities;

/// <summary>A university whose students may sign up. Sign-up is allowed only for its e-mail domain.</summary>
public class University : FullAuditedAggregateRoot<Guid>
{
    public string Name { get; private set; } = string.Empty;
    public string Code { get; private set; } = string.Empty;

    /// <summary>Allowed e-mail domain, for example "cu.edu.eg". Sub-domains ("std.eng.cu.edu.eg") match too.</summary>
    public string EmailDomain { get; private set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    protected University()
    {
    }

    public University(Guid id, string name, string code, string emailDomain) : base(id)
    {
        Name = Check.NotNullOrWhiteSpace(name, nameof(name), DashboardConsts.MaxNameLength);
        Code = Check.NotNullOrWhiteSpace(code, nameof(code), RideConsts.MaxUniversityCodeLength);
        SetEmailDomain(emailDomain);
    }

    public void SetEmailDomain(string emailDomain)
    {
        EmailDomain = Check.NotNullOrWhiteSpace(emailDomain, nameof(emailDomain), RideConsts.MaxEmailDomainLength)
            .Trim().TrimStart('@').ToLowerInvariant();
    }

    public bool Accepts(string emailDomain)
    {
        var domain = emailDomain.Trim().ToLowerInvariant();
        return domain == EmailDomain || domain.EndsWith("." + EmailDomain, StringComparison.Ordinal);
    }
}
