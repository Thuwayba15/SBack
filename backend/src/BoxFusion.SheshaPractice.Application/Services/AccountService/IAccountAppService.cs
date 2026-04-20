using Abp.Application.Services;
using BoxFusion.SheshaPractice.Common.Services.AccountService.DTO;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace BoxFusion.SheshaPractice.Common.Services.AccountService;

public interface IAccountAppService : IApplicationService
{
    Task<RegisterOutput> Register(RegisterInput input);
    Task<List<RegistrationFacilityDto>> GetActiveFacilities();
    Task<RegistrationProfileDto> GetMyProfile();
}
