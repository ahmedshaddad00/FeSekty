namespace FeSekty.Reviews;

public static class ReviewConsts
{
    public const int MinStars = 1;
    public const int MaxStars = 5;
    public const int MaxCommentLength = 2000;
}

public enum ReviewTargetRole { Driver = 0, Rider = 1 }
