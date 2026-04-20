using Abp.Application.Services;
using Abp.Application.Services.Dto;
using BoxFusion.SheshaPractice.Common.Services.AccountService.DTO;
using System.Threading.Tasks;

namespace BoxFusion.SheshaPractice.Common.Services.AccountService;

public interface IMedUserRegistrationAppService : IApplicationService
{
    Task<PagedResultDto<RegistrationProfileDto>> GetUsers(GetUserRegistrationsInput input);
    Task<RegistrationProfileDto> GetUserRegistration(EntityDto<long> input);
    Task<ListResultDto<RegistrationProfileDto>> GetPendingClinicianApprovals();
    Task<RegistrationProfileDto> ApproveClinician(ApproveClinicianInput input);
    Task<RegistrationProfileDto> RejectClinician(RejectClinicianInput input);
}
