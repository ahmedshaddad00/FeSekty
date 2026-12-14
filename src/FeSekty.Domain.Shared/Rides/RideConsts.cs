namespace FeSekty.Rides;

public static class RideConsts
{
    public const int MaxPlaceLength = 200;
    public const int MaxCurrencyLength = 8;
    public const int MaxSeats = 8;
    public const int MaxDays = 31;
    public const int MaxUniversityCodeLength = 16;
    public const int MaxEmailDomainLength = 128;
    public const int MaxFileReferenceLength = 512;
}

public enum RideStatus { Active = 0, Cancelled = 1, InProgress = 2, Completed = 3 }

public enum RideJoinRequestStatus { Pending = 0, Accepted = 1, Rejected = 2, Cancelled = 3 }
