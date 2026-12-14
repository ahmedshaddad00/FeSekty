using System;
using System.ComponentModel.DataAnnotations;
using Volo.Abp.Application.Dtos;

namespace FeSekty.Dashboard;

public class UniversityListInput : PagedAndSortedResultRequestDto
{
    public string? Filter { get; set; }
    public bool? IsActive { get; set; }
}

public class UniversityDto : EntityDto<Guid>
{
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string EmailDomain { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public DateTime CreationTime { get; set; }
}

public class CreateUniversityDto
{
    [Required]
    [StringLength(128)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [StringLength(16)]
    public string Code { get; set; } = string.Empty;

    [Required]
    [StringLength(128)]
    public string EmailDomain { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;
}

/// <summary>Name and Code are fixed after creation; only the e-mail domain and active flag change.</summary>
public class UpdateUniversityDto
{
    [Required]
    [StringLength(128)]
    public string EmailDomain { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;
}
