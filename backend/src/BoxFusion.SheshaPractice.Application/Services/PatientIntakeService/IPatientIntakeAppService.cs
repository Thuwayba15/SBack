using Abp.Application.Services;
using BoxFusion.SheshaPractice.Common.Services.PatientIntakeService.DTO;
using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;

namespace BoxFusion.SheshaPractice.Common.Services.PatientIntakeService;

public interface IPatientIntakeAppService : IApplicationService
{
    Task<PatientCheckInOutput> CheckIn(PatientCheckInInput input);
    Task<CaptureSymptomsOutput> CaptureSymptoms(CaptureSymptomsInput input);
    Task<ExtractSymptomsOutput> ExtractSymptoms(ExtractSymptomsInput input);
    [HttpPost]
    Task<GetIntakeQuestionsOutput> GetQuestions(GetIntakeQuestionsInput input);
    [HttpPost]
    Task<GetIntakeQuestionsOutput> LoadQuestions(GetIntakeQuestionsInput input);
    Task<UrgentCheckOutput> UrgentCheck(UrgentCheckInput input);
    Task<AssessTriageOutput> AssessTriage(AssessTriageInput input);
    Task<AssessTriageOutput> GetCurrentQueueStatus(GetCurrentQueueStatusInput input);
}
