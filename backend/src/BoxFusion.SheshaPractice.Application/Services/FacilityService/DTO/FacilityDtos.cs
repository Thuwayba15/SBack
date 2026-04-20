using Abp.Application.Services.Dto;
using System.ComponentModel.DataAnnotations;

namespace BoxFusion.SheshaPractice.Common.Services.FacilityService.DTO;

public class FacilityDto : EntityDto<int>
{
    public string Name { get; set; }
    public string Code { get; set; }
    public string FacilityType { get; set; }
    public string Province { get; set; }
    public string District { get; set; }
    public string Address { get; set; }
    public bool IsActive { get; set; }
}

public class PagedFacilityResultRequestDto : PagedAndSortedResultRequestDto
{
    public string Keyword { get; set; }
    public bool? IsActive { get; set; }
}

public class CreateUpdateFacilityDto
{
    [Required]
    public string Name { get; set; }
    public string Code { get; set; }
    public string FacilityType { get; set; }
    public string Province { get; set; }
    public string District { get; set; }
    public string Address { get; set; }
    public bool IsActive { get; set; } = true;
}

public class UpdateFacilityDto : CreateUpdateFacilityDto
{
    public int Id { get; set; }
}

public class SetFacilityActivationInput
{
    public int Id { get; set; }
    public bool IsActive { get; set; }
}

public class AssignClinicianFacilityInput
{
    public long ClinicianUserId { get; set; }
    public int FacilityId { get; set; }
}
