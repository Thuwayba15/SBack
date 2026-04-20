using Abp.Application.Services;
using BoxFusion.SheshaPractice.Common.Services.PatientTimelineService.DTO;
using System.Threading.Tasks;

namespace BoxFusion.SheshaPractice.Common.Services.PatientTimelineService;

public interface IPatientTimelineAppService : IApplicationService
{
    Task<PatientTimelineDto> GetPatientTimeline(GetPatientTimelineInput input);
    Task<PatientTimelineDto> GetMyTimeline();
}
