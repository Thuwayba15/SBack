using System;
using System.Collections.Generic;

namespace BoxFusion.SheshaPractice.Common.Services.ConsultationService.DTO;

public class ConsultationInboxDto
{
    public List<ConsultationInboxItemDto> Items { get; set; } = new();
}

public class ConsultationInboxItemDto
{
    public long VisitId { get; set; }
    public long? QueueTicketId { get; set; }
    public long PatientUserId { get; set; }
    public string PatientName { get; set; }
    public string ChiefComplaint { get; set; }
    public string SubjectiveSummary { get; set; }
    public string QueueStatus { get; set; }
    public string UrgencyLevel { get; set; }
    public string EncounterNoteStatus { get; set; }
    public DateTime VisitDate { get; set; }
    public DateTime? FinalizedAt { get; set; }
    public DateTime? LastTranscriptAt { get; set; }
    public string ConsultationPath { get; set; }
}

public class GetConsultationWorkspaceInput
{
    public long VisitId { get; set; }
    public long? QueueTicketId { get; set; }
}

public class ConsultationWorkspaceDto
{
    public long VisitId { get; set; }
    public long? QueueTicketId { get; set; }
    public string VisitStatus { get; set; }
    public ConsultationPatientContextDto PatientContext { get; set; }
    public EncounterNoteDto EncounterNote { get; set; }
    public ConsultationVitalSignsDto LatestVitals { get; set; }
    public List<ConsultationTranscriptDto> Transcripts { get; set; } = new();
}

public class ConsultationPatientContextDto
{
    public long PatientUserId { get; set; }
    public string PatientName { get; set; }
    public int? FacilityId { get; set; }
    public string ChiefComplaint { get; set; }
    public string SubjectiveSummary { get; set; }
    public string UrgencyLevel { get; set; }
    public string QueueStatus { get; set; }
    public DateTime VisitDate { get; set; }
}

public class SaveVitalsInput
{
    public long VisitId { get; set; }
    public string Phase { get; set; }
    public int? BloodPressureSystolic { get; set; }
    public int? BloodPressureDiastolic { get; set; }
    public int? HeartRate { get; set; }
    public int? RespiratoryRate { get; set; }
    public decimal? TemperatureCelsius { get; set; }
    public int? OxygenSaturation { get; set; }
    public decimal? BloodGlucose { get; set; }
    public decimal? WeightKg { get; set; }
}

public class ConsultationVitalSignsDto
{
    public long Id { get; set; }
    public long VisitId { get; set; }
    public string Phase { get; set; }
    public bool IsLatest { get; set; }
    public int? BloodPressureSystolic { get; set; }
    public int? BloodPressureDiastolic { get; set; }
    public int? HeartRate { get; set; }
    public int? RespiratoryRate { get; set; }
    public decimal? TemperatureCelsius { get; set; }
    public int? OxygenSaturation { get; set; }
    public decimal? BloodGlucose { get; set; }
    public decimal? WeightKg { get; set; }
    public DateTime RecordedAt { get; set; }
}

public class SaveEncounterNoteDraftInput
{
    public long VisitId { get; set; }
    public string Subjective { get; set; }
    public string Objective { get; set; }
    public string Assessment { get; set; }
    public string Plan { get; set; }
    public string ClinicianTimelineSummary { get; set; }
    public string PatientTimelineSummary { get; set; }
}

public class EncounterNoteDto
{
    public long Id { get; set; }
    public long VisitId { get; set; }
    public string IntakeSubjective { get; set; }
    public string Subjective { get; set; }
    public string Objective { get; set; }
    public string Assessment { get; set; }
    public string Plan { get; set; }
    public string ClinicianTimelineSummary { get; set; }
    public string PatientTimelineSummary { get; set; }
    public string Status { get; set; }
    public DateTime? FinalizedAt { get; set; }
}

public class AttachConsultationTranscriptInput
{
    public long VisitId { get; set; }
    public string InputMode { get; set; }
    public string RawTranscriptText { get; set; }
    public string TranslatedTranscriptText { get; set; }
    public string LanguageDetected { get; set; }
}

public class ConsultationTranscriptDto
{
    public long Id { get; set; }
    public long EncounterNoteId { get; set; }
    public string InputMode { get; set; }
    public string RawTranscriptText { get; set; }
    public string TranslatedTranscriptText { get; set; }
    public string LanguageDetected { get; set; }
    public DateTime CapturedAt { get; set; }
}

public class GenerateConsultationDraftInput
{
    public long VisitId { get; set; }
}

public class ConsultationAiDraftDto
{
    public long VisitId { get; set; }
    public long EncounterNoteId { get; set; }
    public string Source { get; set; }
    public DateTime GeneratedAt { get; set; }
    public string Subjective { get; set; }
    public string Assessment { get; set; }
    public string Plan { get; set; }
    public string Summary { get; set; }
}

public class FinalizeEncounterNoteInput
{
    public long VisitId { get; set; }
    public string ClinicianTimelineSummary { get; set; }
    public string PatientTimelineSummary { get; set; }
}
