namespace BoxFusion.SheshaPractice.Domain.Enums;

public static class MedPatientIntakeConstants
{
    public const string UnassignedPathwayKey = "unassigned";
    public const string GeneralFallbackPathwayKey = "general_unspecified_complaint";
    public const string DefaultPathwayKey = GeneralFallbackPathwayKey;

    public const string VisitStatusIntakeInProgress = "IntakeInProgress";
    public const string VisitStatusTriageCompleted = "TriageCompleted";
    public const string VisitStatusQueued = "Queued";
    public const string VisitStatusInConsultation = "InConsultation";
    public const string VisitStatusCompleted = "Completed";
    public const string VisitStatusCancelled = "Cancelled";

    public const string ExtractionSourceAi = "ai";
    public const string ExtractionSourceDeterministicFallback = "deterministic_fallback";
    public const string IntakeModeApprovedJson = "approved_json";
    public const string IntakeModeApcFallback = "apc_fallback";

    public const string QueueStatusWaiting = "waiting";
    public const string QueueStatusCalled = "called";
    public const string QueueStatusInConsultation = "in_consultation";
    public const string QueueStatusCompleted = "completed";
    public const string QueueStatusCancelled = "cancelled";

    public const string QueueEventEntered = "entered_queue";
    public const string QueueEventStatusChanged = "status_changed";
    public const string QueueEventConsultationStarted = "consultation_started";

    public const string EncounterNoteStatusDraft = "draft";
    public const string EncounterNoteStatusFinalized = "finalized";

    public const string TranscriptInputModeTyped = "typed";
    public const string TranscriptInputModeAudioUpload = "audio_upload";

    public const string VitalSignsPhaseTriage = "triage";
    public const string VitalSignsPhaseConsultation = "consultation";
}
