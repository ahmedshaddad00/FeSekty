namespace FeSekty.Notifications;

public static class NotificationConsts
{
    public const int MaxTitleLength = 200;
    public const int MaxMessageLength = 1000;
    public const int MaxTargetUrlLength = 512;
}

public enum NotificationType
{
    DriverApplication = 0,
    Complaint = 1,
    RideCancelled = 2,
    Review = 3,
    Route = 4,
    UserBanned = 5
}
