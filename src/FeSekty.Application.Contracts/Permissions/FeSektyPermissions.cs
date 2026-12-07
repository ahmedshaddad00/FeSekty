namespace FeSekty.Permissions;

public static class FeSektyPermissions
{
    public const string GroupName = "FeSekty";

    public const string Dashboard = GroupName + ".Dashboard";

    public static class DriverApplications
    {
        public const string Default = GroupName + ".DriverApplications";
        public const string Review = Default + ".Review";
    }

    public static class Riders
    {
        public const string Default = GroupName + ".Riders";
        public const string Manage = Default + ".Manage";
    }

    public static class Drivers
    {
        public const string Default = GroupName + ".Drivers";
        public const string Manage = Default + ".Manage";
    }

    public static class Routes
    {
        public const string Default = GroupName + ".Routes";
        public const string Create = Default + ".Create";
        public const string Edit = Default + ".Edit";
    }

    public const string AuditLogs = GroupName + ".AuditLogs";
}
