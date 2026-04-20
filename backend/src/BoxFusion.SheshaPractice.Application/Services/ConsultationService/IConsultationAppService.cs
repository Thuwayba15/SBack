using Abp.Application.Services;
using BoxFusion.SheshaPractice.Common.Services.ConsultationService.DTO;
using System.Threading.Tasks;

namespace BoxFusion.SheshaPractice.Common.Services.ConsultationService;

public interface IConsultationAppService : IApplicationService
{
    Task<ConsultationInboxDto> GetConsultationInbox();
    Task<ConsultationWorkspaceDto> GetConsultationWorkspace(GetConsultationWorkspaceInput input);
    Task<ConsultationVitalSignsDto> SaveVitals(SaveVitalsInput input);
    Task<EncounterNoteDto> SaveEncounterNoteDraft(SaveEncounterNoteDraftInput input);
    Task<ConsultationTranscriptDto> AttachConsultationTranscript(AttachConsultationTranscriptInput input);
    Task<ConsultationAiDraftDto> GenerateSubjectiveDraft(GenerateConsultationDraftInput input);
    Task<ConsultationAiDraftDto> GenerateAssessmentPlanDraft(GenerateConsultationDraftInput input);
    Task<EncounterNoteDto> FinalizeEncounterNote(FinalizeEncounterNoteInput input);
}
