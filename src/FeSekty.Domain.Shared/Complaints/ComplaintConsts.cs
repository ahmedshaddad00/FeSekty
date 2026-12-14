namespace FeSekty.Complaints;

public static class ComplaintConsts
{
    public const int MaxSubjectLength = 200;
    public const int MaxDescriptionLength = 4000;
    public const int MaxResolutionNoteLength = 2000;
}

public enum ComplaintPriority { Low = 0, Medium = 1, High = 2 }

public enum ComplaintStatus { Open = 0, InReview = 1, Resolved = 2 }
