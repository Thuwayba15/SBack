using Abp.Application.Services;
using Abp.Application.Services.Dto;
using BoxFusion.SheshaPractice.Common.Services.FacilityService.DTO;
using System.Threading.Tasks;

namespace BoxFusion.SheshaPractice.Common.Services.FacilityService;

public interface IFacilityAppService : IApplicationService
{
    Task<PagedResultDto<FacilityDto>> GetAll(PagedFacilityResultRequestDto input);
    Task<FacilityDto> Get(EntityDto<int> input);
    Task<FacilityDto> Create(CreateUpdateFacilityDto input);
    Task<FacilityDto> Update(UpdateFacilityDto input);
    Task Delete(EntityDto<int> input);
    Task<FacilityDto> SetActivation(SetFacilityActivationInput input);
    Task AssignClinician(AssignClinicianFacilityInput input);
    Task<ListResultDto<FacilityDto>> GetActiveList();
}
