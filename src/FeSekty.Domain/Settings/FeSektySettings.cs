namespace FeSekty.Settings;

public static class FeSektySettings
{
    private const string Prefix = "FeSekty";

    public static class Admin
    {
        private const string AdminPrefix = Prefix + ".Admin";
        public const string IsActive = AdminPrefix + ".IsActive";
        public const string EmailNotifications = AdminPrefix + ".EmailNotifications";
        public const string NewDriverAlerts = AdminPrefix + ".NewDriverAlerts";
        public const string ComplaintAlerts = AdminPrefix + ".ComplaintAlerts";
        public const string WeeklyReport = AdminPrefix + ".WeeklyReport";
    }
}
