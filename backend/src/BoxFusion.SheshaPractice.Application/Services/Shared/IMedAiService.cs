using BoxFusion.SheshaPractice.Common.Services.ConsultationService.DTO;
using BoxFusion.SheshaPractice.Common.Services.PatientIntakeService.DTO;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace BoxFusion.SheshaPractice.Common.Services.Shared;

public interface IMedAiService
{
    Task<ExtractSymptomsOutput> TryExtractSymptomsAsync(string freeText, List<string> selectedSymptoms);
    Task<ConsultationAiDraftDto> TryGenerateSubjectiveDraftAsync(string intakeSubjective, string existingSubjective, string transcriptText);
    Task<ConsultationAiDraftDto> TryGenerateAssessmentPlanDraftAsync(string subjective, string objective, string triageSummary, string vitalsSummary);
}
