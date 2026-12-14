using System;
using System.Collections.Generic;
using FeSekty.Reviews;
using Volo.Abp.Application.Dtos;

namespace FeSekty.Dashboard;

public class ReviewListInput : PagedAndSortedResultRequestDto
{
    public string? Filter { get; set; }

    /// <summary>Pill filter: "driver", "rider", "5", "4", "3" or "low" (2 stars and below).</summary>
    public string? Status { get; set; }
}

public class ReviewDto : EntityDto<Guid>
{
    public Guid RideId { get; set; }
    public Guid ReviewerUserId { get; set; }
    public string? ReviewerName { get; set; }
    public Guid TargetUserId { get; set; }
    public string? TargetName { get; set; }
    public ReviewTargetRole TargetRole { get; set; }
    public int Stars { get; set; }
    public string? Comment { get; set; }
    public bool IsFlagged { get; set; }
    public DateTime CreationTime { get; set; }
}

public class ReviewStatsDto
{
    public double Average { get; set; }
    public int Total { get; set; }
    public int Flagged { get; set; }

    /// <summary>Count per star value, keys 1..5.</summary>
    public Dictionary<int, int> Distribution { get; set; } = new();
}
