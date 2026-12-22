using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using FeSekty.Permissions;
using FeSekty.Universities;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp.Application.Dtos;
using Volo.Abp.AuditLogging;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Identity;

namespace FeSekty.Dashboard;

[Authorize(FeSektyPermissions.AuditLogs)]
public class AuditLogAppService : FeSektyAppService, IAuditLogAppService
{
    // How far back the admin activity list looks (latest N raw audit / security log rows).
    private const int Window = 1000;

    // (service, method) -> localization key suffix of the readable action.
    private static readonly Dictionary<string, (string Key, string Category)> KnownActions = new(StringComparer.OrdinalIgnoreCase)
    {
        ["DriverApplication.Approve"] = ("ApprovedDriver", "approvals"),
        ["DriverApplication.Reject"] = ("RejectedApplication", "approvals"),
        ["Driver.Ban"] = ("BannedDriver", "changes"),
        ["Driver.Block"] = ("BlockedDriver", "changes"),
        ["Driver.Suspend"] = ("SuspendedDriver", "changes"),
        ["DriverApplication.Ban"] = ("BannedApplicant", "changes"),
        ["Driver.Activate"] = ("ActivatedDriver", "changes"),
        ["Rider.Ban"] = ("BannedRider", "changes"),
        ["Rider.Block"] = ("BlockedRider", "changes"),
        ["Rider.Suspend"] = ("SuspendedRider", "changes"),
        ["Rider.Activate"] = ("ActivatedRider", "changes"),
        ["RideRoute.Create"] = ("CreatedRoute", "changes"),
        ["RideRoute.Update"] = ("EditedRoute", "changes"),
        ["RideRoute.Activate"] = ("ActivatedRoute", "changes"),
        ["RideRoute.Deactivate"] = ("DeactivatedRoute", "changes"),
        ["Complaint.StartReview"] = ("StartedComplaintReview", "changes"),
        ["Complaint.Resolve"] = ("ResolvedComplaint", "changes"),
        ["Review.Flag"] = ("FlaggedReview", "changes"),
        ["Review.Unflag"] = ("UnflaggedReview", "changes"),
        ["RideAdmin.Cancel"] = ("CancelledRide", "changes"),
        ["RideRequest.Approve"] = ("ApprovedRequest", "approvals"),
        ["RideRequest.Reject"] = ("RejectedRequest", "approvals"),
        ["UniversityAdmin.Create"] = ("CreatedUniversity", "changes"),
        ["UniversityAdmin.Update"] = ("EditedUniversity", "changes"),
        ["UniversityAdmin.Activate"] = ("ActivatedUniversity", "changes"),
        ["UniversityAdmin.Deactivate"] = ("DeactivatedUniversity", "changes"),
        ["AdminManagement.Remove"] = ("RemovedAdmin", "deletions")
    };

    // Housekeeping calls that are not admin actions worth listing.
    private static readonly HashSet<string> Ignored = new(StringComparer.OrdinalIgnoreCase)
    {
        "Notification.MarkAsRead", "Notification.MarkAllAsRead", "AdminProfile.SetActive"
    };

    private static readonly Regex GuidPattern = new(@"[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}");

    private readonly IAuditLogRepository _auditLogs;
    private readonly IIdentitySecurityLogRepository _securityLogs;
    private readonly IRepository<IdentityUser, Guid> _users;
    private readonly IRepository<RiderProfile, Guid> _riders;
    private readonly IRepository<DriverProfile, Guid> _drivers;
    private readonly IRepository<DriverApplication, Guid> _applications;
    private readonly IRepository<RideRoute, Guid> _routes;
    private readonly IRepository<University, Guid> _universities;

    public AuditLogAppService(
        IAuditLogRepository auditLogs,
        IIdentitySecurityLogRepository securityLogs,
        IRepository<IdentityUser, Guid> users,
        IRepository<RiderProfile, Guid> riders,
        IRepository<DriverProfile, Guid> drivers,
        IRepository<DriverApplication, Guid> applications,
        IRepository<RideRoute, Guid> routes,
        IRepository<University, Guid> universities)
    {
        _auditLogs = auditLogs;
        _securityLogs = securityLogs;
        _users = users;
        _riders = riders;
        _drivers = drivers;
        _applications = applications;
        _routes = routes;
        _universities = universities;
    }

    public async Task<PagedResultDto<AuditLogItemDto>> GetListAsync(AuditLogListInput input)
    {
        var entries = new List<(AuditLogItemDto Dto, Guid? TargetId)>();

        var logs = await _auditLogs.GetListAsync(sorting: "executionTime desc", maxResultCount: Window, skipCount: 0, includeDetails: true);
        foreach (var log in logs)
        {
            // Anonymous requests and plain page/data reads are noise for an admin activity log.
            if (string.IsNullOrEmpty(log.UserName) || string.Equals(log.HttpMethod, "GET", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            // Rider/driver calls from the mobile app are not admin activity.
            if (log.Url != null && log.Url.StartsWith("/api/mobile/", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var action = log.Actions
                .Where(a => !a.MethodName.StartsWith("Get", StringComparison.OrdinalIgnoreCase)
                    && !a.MethodName.Equals("OnPostRenderView", StringComparison.OrdinalIgnoreCase)
                    && !a.ServiceName.EndsWith("Model", StringComparison.Ordinal))
                .Select(a => new { a, Key = ShortService(a.ServiceName) + "." + StripAsync(a.MethodName) })
                .FirstOrDefault(x => !Ignored.Contains(x.Key));
            if (action == null)
            {
                continue;
            }

            var (text, category) = Describe(action.Key);
            var match = GuidPattern.Match(action.a.Parameters ?? string.Empty);
            entries.Add((new AuditLogItemDto
            {
                Id = log.Id,
                ExecutionTime = log.ExecutionTime,
                UserName = log.UserName,
                HttpMethod = log.HttpMethod,
                Url = log.Url,
                HttpStatusCode = log.HttpStatusCode,
                Action = action.Key,
                ActionText = text,
                Category = category,
                ClientIpAddress = log.ClientIpAddress
            }, match.Success ? Guid.Parse(match.Value) : null));
        }

        var logins = await _securityLogs.GetListAsync(sorting: "creationTime desc", maxResultCount: Window, skipCount: 0,
            action: IdentitySecurityLogActionConsts.LoginSucceeded);
        foreach (var login in logins.Where(x => !string.IsNullOrEmpty(x.UserName)))
        {
            entries.Add((new AuditLogItemDto
            {
                Id = login.Id,
                ExecutionTime = login.CreationTime,
                UserName = login.UserName,
                Action = "Account.Login",
                ActionText = L["Audit:LoggedIn"],
                Category = "logins",
                ClientIpAddress = login.ClientIpAddress
            }, null));
        }

        var names = await GetTargetNamesAsync(entries.Where(x => x.TargetId.HasValue).Select(x => x.TargetId!.Value).Distinct().ToList());
        foreach (var (dto, id) in entries)
        {
            dto.Target = id.HasValue && names.TryGetValue(id.Value, out var name) ? name : null;
        }

        IEnumerable<AuditLogItemDto> result = entries.Select(x => x.Dto);
        var status = input.Status?.Trim().ToLowerInvariant();
        if (!string.IsNullOrEmpty(status))
        {
            result = result.Where(x => x.Category == status);
        }

        var filter = (input.Filter ?? input.UserName)?.Trim();
        if (!string.IsNullOrEmpty(filter))
        {
            result = result.Where(x =>
                Contains(x.UserName, filter) || Contains(x.ActionText, filter) || Contains(x.Target, filter) || Contains(x.ClientIpAddress, filter));
        }

        var list = result.OrderByDescending(x => x.ExecutionTime).ToList();
        return new PagedResultDto<AuditLogItemDto>(list.Count, list.Skip(input.SkipCount).Take(input.MaxResultCount).ToList());
    }

    private (string Text, string Category) Describe(string key)
    {
        if (KnownActions.TryGetValue(key, out var known))
        {
            return (L["Audit:" + known.Key], known.Category);
        }

        var parts = key.Split('.');
        var entity = Humanize(parts[0]);
        var method = parts.Length > 1 ? parts[1] : string.Empty;
        if (method.StartsWith("Delete", StringComparison.OrdinalIgnoreCase) || method.StartsWith("Remove", StringComparison.OrdinalIgnoreCase))
        {
            return (L["Audit:Deleted", entity], "deletions");
        }

        if (method.StartsWith("Approve", StringComparison.OrdinalIgnoreCase) || method.StartsWith("Reject", StringComparison.OrdinalIgnoreCase))
        {
            return (Humanize(method) + " " + entity, "approvals");
        }

        if (method.StartsWith("Create", StringComparison.OrdinalIgnoreCase))
        {
            return (L["Audit:Created", entity], "changes");
        }

        return (L["Audit:Updated", entity], "changes");
    }

    private async Task<Dictionary<Guid, string>> GetTargetNamesAsync(List<Guid> ids)
    {
        var names = new Dictionary<Guid, string>();
        if (ids.Count == 0)
        {
            return names;
        }

        var riders = await AsyncExecuter.ToListAsync((await _riders.GetQueryableAsync()).Where(x => ids.Contains(x.Id)).Select(x => new { x.Id, x.UserId }));
        var drivers = await AsyncExecuter.ToListAsync((await _drivers.GetQueryableAsync()).Where(x => ids.Contains(x.Id)).Select(x => new { x.Id, x.UserId }));
        var apps = await AsyncExecuter.ToListAsync((await _applications.GetQueryableAsync()).Where(x => ids.Contains(x.Id)).Select(x => new { x.Id, x.UserId, x.FullName }));

        var userIds = ids.Concat(riders.Select(x => x.UserId)).Concat(drivers.Select(x => x.UserId)).Concat(apps.Select(x => x.UserId)).Distinct().ToList();
        var users = (await AsyncExecuter.ToListAsync((await _users.GetQueryableAsync()).Where(x => userIds.Contains(x.Id))))
            .ToDictionary(x => x.Id, x => string.IsNullOrWhiteSpace(x.Name) ? x.UserName : (x.Name + " " + x.Surname).Trim());

        foreach (var u in users.Where(u => ids.Contains(u.Key)))
        {
            names[u.Key] = u.Value;
        }

        foreach (var r in riders)
        {
            if (users.TryGetValue(r.UserId, out var n)) { names[r.Id] = n; }
        }

        foreach (var d in drivers)
        {
            if (users.TryGetValue(d.UserId, out var n)) { names[d.Id] = n; }
        }

        foreach (var a in apps)
        {
            names[a.Id] = !string.IsNullOrWhiteSpace(a.FullName) ? a.FullName : users.GetValueOrDefault(a.UserId) ?? string.Empty;
        }

        foreach (var r in await AsyncExecuter.ToListAsync((await _routes.GetQueryableAsync()).Where(x => ids.Contains(x.Id)).Select(x => new { x.Id, x.Name })))
        {
            names[r.Id] = r.Name;
        }

        foreach (var u in await AsyncExecuter.ToListAsync((await _universities.GetQueryableAsync()).Where(x => ids.Contains(x.Id)).Select(x => new { x.Id, x.Name })))
        {
            names[u.Id] = u.Name;
        }

        return names;
    }

    private static string ShortService(string serviceName)
    {
        var name = serviceName.Split('.').Last();
        if (name.StartsWith('I') && name.Length > 1 && char.IsUpper(name[1]))
        {
            name = name.Substring(1);
        }

        return name.EndsWith("AppService") ? name[..^"AppService".Length] : name.EndsWith("Controller") ? name[..^"Controller".Length] : name;
    }

    private static string StripAsync(string method) => method.EndsWith("Async") ? method[..^5] : method;

    private static string Humanize(string name) => Regex.Replace(name, "(?<=[a-z])([A-Z])", " $1").ToLowerInvariant();

    private static bool Contains(string? value, string filter) =>
        value != null && value.Contains(filter, StringComparison.OrdinalIgnoreCase);
}
