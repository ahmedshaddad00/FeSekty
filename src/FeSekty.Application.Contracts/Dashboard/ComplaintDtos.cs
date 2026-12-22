using System;
using System.ComponentModel.DataAnnotations;
using FeSekty.Complaints;
using Volo.Abp.Application.Dtos;

namespace FeSekty.Dashboard;

public class ComplaintListInput : PagedAndSortedResultRequestDto
{
    public string? Filter { get; set; }
    public ComplaintStatus? Status { get; set; }
}

public class ComplaintDto : EntityDto<Guid>
{
    public int Number { get; set; }
    public string? FromName { get; set; }
    public string? FromRole { get; set; }
    public string? AgainstName { get; set; }
    public string? AgainstRole { get; set; }
    public Guid FromUserId { get; set; }
    public Guid? AgainstUserId { get; set; }
    public Guid? RideId { get; set; }
    public string Subject { get; set; } = string.Empty;
    public string? Description { get; set; }
    public ComplaintPriority Priority { get; set; }
    public ComplaintStatus Status { get; set; }
    public bool IsSos { get; set; }
    public DateTime? ResolvedAt { get; set; }
    public string? ResolutionNote { get; set; }
    public DateTime CreationTime { get; set; }
}

public class ComplaintStatsDto
{
    public int Open { get; set; }
    public int InReview { get; set; }
    public int Resolved { get; set; }
    public int ResolvedThisMonth { get; set; }
    public int ResolvedLastMonth { get; set; }
}

public class ResolveComplaintInput
{
    [StringLength(ComplaintConsts.MaxResolutionNoteLength)]
    public string? Note { get; set; }
}
