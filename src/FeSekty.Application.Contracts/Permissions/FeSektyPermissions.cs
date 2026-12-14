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

    public static class Rides
    {
        public const string Default = GroupName + ".Rides";
        public const string Manage = Default + ".Manage";
    }

    public static class Requests
    {
        public const string Default = GroupName + ".Requests";
        public const string Manage = Default + ".Manage";
    }

    public static class Complaints
    {
        public const string Default = GroupName + ".Complaints";
        public const string Manage = Default + ".Manage";
    }

    public static class Reviews
    {
        public const string Default = GroupName + ".Reviews";
        public const string Manage = Default + ".Manage";
    }

    public const string Reports = GroupName + ".Reports";
    public const string Notifications = GroupName + ".Notifications";

    public static class Universities
    {
        public const string Default = GroupName + ".Universities";
        public const string Manage = Default + ".Manage";
    }
}
