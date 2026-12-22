using System.Collections.Generic;

namespace FeSekty.Dashboard;

/// <summary>Roles that give access to the admin portal. The names shown to people come from the "Role:*" texts.</summary>
public static class PortalRoles
{
    /// <summary>Shown as "Super Admin". The key stays "admin" because the framework seeds and grants that role itself.</summary>
    public const string SuperAdmin = "admin";
    public const string Manager = "Manager";
    public const string Support = "Support";

    public static readonly IReadOnlyList<string> All = new[] { SuperAdmin, Manager, Support };
}
