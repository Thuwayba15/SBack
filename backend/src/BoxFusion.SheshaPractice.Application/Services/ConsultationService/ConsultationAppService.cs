using Abp.Domain.Repositories;
using Abp.Timing;
using Abp.UI;
using BoxFusion.SheshaPractice.Common.Services.ConsultationService.DTO;
using BoxFusion.SheshaPractice.Common.Services.Shared;
using BoxFusion.SheshaPractice.Domain.Domain;
using BoxFusion.SheshaPractice.Domain.Enums;
using Shesha;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace BoxFusion.SheshaPractice.Common.Services.ConsultationService;

public class ConsultationAppService : SheshaAppServiceBase, IConsultationAppService
{
    private readonly IRepository<Visit, long> _visitRepository;
    private readonly IRepository<SymptomIntake, long> _symptomRepository;
    private readonly IRepository<TriageAssessment, long> _triageRepository;
    private readonly IRepository<QueueTicket, long> _queueRepository;
    private readonly IRepository<EncounterNote, long> _noteRepository;
    private readonly IRepository<VitalSigns, long> _vitalsRepository;
    private readonly IRepository<ConsultationTranscript, long> _transcriptRepository;
    private readonly MedAuthHelper _medAuthHelper;
    private readonly IConsultationDraftGenerator _consultationDraftGenerator;
    private readonly IConsultationPathwayGuidanceResolver _consultationPathwayGuidanceResolver;

    public ConsultationAppService(
        IRepository<Visit, long> visitRepository,
        IRepository<SymptomIntake, long> symptomRepository,
        IRepository<TriageAssessment, long> triageRepository,
        IRepository<QueueTicket, long> queueRepository,
        IRepository<EncounterNote, long> noteRepository,
        IRepository<VitalSigns, long> vitalsRepository,
        IRepository<ConsultationTranscript, long> transcriptRepository,
        MedAuthHelper medAuthHelper,
        IConsultationDraftGenerator consultationDraftGenerator,
        IConsultationPathwayGuidanceResolver consultationPathwayGuidanceResolver)
    {
        _visitRepository = visitRepository;
        _symptomRepository = symptomRepository;
        _triageRepository = triageRepository;
        _queueRepository = queueRepository;
        _noteRepository = noteRepository;
        _vitalsRepository = vitalsRepository;
        _transcriptRepository = transcriptRepository;
        _medAuthHelper = medAuthHelper;
        _consultationDraftGenerator = consultationDraftGenerator;
        _consultationPathwayGuidanceResolver = consultationPathwayGuidanceResolver;
    }

    public async Task<ConsultationInboxDto> GetConsultationInbox()
    {
        var clinicianId = GetCurrentUserId();
        await _medAuthHelper.EnsureApprovedClinicianAsync(clinicianId);
        var visits = (await _visitRepository.GetAllListAsync(x => x.AssignedClinicianUserId == clinicianId)).OrderByDescending(x => x.VisitDate).ToList();
        var intake = await _symptomRepository.GetAllListAsync();
        var triage = await _triageRepository.GetAllListAsync();
        var queue = await _queueRepository.GetAllListAsync();
        var notes = await _noteRepository.GetAllListAsync();
        var transcripts = await _transcriptRepository.GetAllListAsync();

        return new ConsultationInboxDto
        {
            Items = visits.Select(visit =>
            {
                var note = notes.Where(x => x.VisitId == visit.Id).OrderByDescending(x => x.Id).FirstOrDefault();
                var ticket = queue.Where(x => x.VisitId == visit.Id).OrderByDescending(x => x.LastStatusChangedAt).FirstOrDefault();
                var triageAssessment = triage.Where(x => x.VisitId == visit.Id).OrderByDescending(x => x.Id).FirstOrDefault();
                var symptom = intake.Where(x => x.VisitId == visit.Id).OrderByDescending(x => x.Id).FirstOrDefault();
                var lastTranscript = note == null ? null : transcripts.Where(x => x.EncounterNoteId == note.Id).OrderByDescending(x => x.CapturedAt).FirstOrDefault();
                return new ConsultationInboxItemDto
                {
                    VisitId = visit.Id,
                    QueueTicketId = ticket?.Id,
                    PatientUserId = visit.PatientUserId,
                    PatientName = $"Patient {visit.PatientUserId}",
                    ChiefComplaint = symptom?.FreeTextComplaint ?? string.Empty,
                    SubjectiveSummary = symptom?.SubjectiveSummary ?? string.Empty,
                    QueueStatus = ticket?.QueueStatus ?? string.Empty,
                    UrgencyLevel = triageAssessment?.UrgencyLevel ?? string.Empty,
                    EncounterNoteStatus = note?.Status ?? MedPatientIntakeConstants.EncounterNoteStatusDraft,
                    VisitDate = visit.VisitDate,
                    FinalizedAt = note?.FinalizedAt,
                    LastTranscriptAt = lastTranscript?.CapturedAt,
                    ConsultationPath = ticket == null ? $"/clinician/consultation?visitId={visit.Id}" : $"/clinician/consultation?visitId={visit.Id}&queueTicketId={ticket.Id}"
                };
            }).ToList()
        };
    }

    public async Task<ConsultationWorkspaceDto> GetConsultationWorkspace(GetConsultationWorkspaceInput input)
    {
        await _medAuthHelper.EnsureApprovedClinicianAsync(GetCurrentUserId());
        var visit = await EnsureAccessibleVisitAsync(input.VisitId, input.QueueTicketId);
        var symptom = (await _symptomRepository.GetAllListAsync(x => x.VisitId == visit.Id)).OrderByDescending(x => x.Id).FirstOrDefault();
        var triage = (await _triageRepository.GetAllListAsync(x => x.VisitId == visit.Id)).OrderByDescending(x => x.Id).FirstOrDefault();
        var queue = input.QueueTicketId.HasValue ? await _queueRepository.GetAsync(input.QueueTicketId.Value) : (await _queueRepository.GetAllListAsync(x => x.VisitId == visit.Id)).OrderByDescending(x => x.LastStatusChangedAt).FirstOrDefault();
        var note = await GetOrCreateEncounterNoteAsync(visit, symptom);
        var latestVitals = (await _vitalsRepository.GetAllListAsync(x => x.VisitId == visit.Id && x.IsLatest)).OrderByDescending(x => x.RecordedAt).FirstOrDefault();
        var transcripts = (await _transcriptRepository.GetAllListAsync(x => x.EncounterNoteId == note.Id)).OrderByDescending(x => x.CapturedAt).Take(10).ToList();

        return new ConsultationWorkspaceDto
        {
            VisitId = visit.Id,
            QueueTicketId = queue?.Id,
            VisitStatus = visit.Status,
            PatientContext = new ConsultationPatientContextDto
            {
                PatientUserId = visit.PatientUserId,
                PatientName = $"Patient {visit.PatientUserId}",
                FacilityId = visit.FacilityId,
                ChiefComplaint = symptom?.FreeTextComplaint ?? string.Empty,
                SubjectiveSummary = symptom?.SubjectiveSummary ?? string.Empty,
                UrgencyLevel = triage?.UrgencyLevel ?? string.Empty,
                QueueStatus = queue?.QueueStatus ?? string.Empty,
                VisitDate = visit.VisitDate
            },
            EncounterNote = Map(note),
            LatestVitals = latestVitals == null ? null : Map(latestVitals),
            Transcripts = transcripts.Select(Map).ToList()
        };
    }

    public async Task<ConsultationVitalSignsDto> SaveVitals(SaveVitalsInput input)
    {
        await _medAuthHelper.EnsureApprovedClinicianAsync(GetCurrentUserId());
        var visit = await EnsureAccessibleVisitAsync(input.VisitId, null);
        EnsureVisitIsEditable(visit);
        var phase = NormalizeVitalPhase(input.Phase);
        var existing = await _vitalsRepository.GetAllListAsync(x => x.VisitId == input.VisitId && x.IsLatest);
        foreach (var record in existing)
        {
            record.IsLatest = false;
            await _vitalsRepository.UpdateAsync(record);
        }

        var vitals = await _vitalsRepository.InsertAsync(new VitalSigns
        {
            VisitId = input.VisitId,
            RecordedByClinicianUserId = GetCurrentUserId(),
            Phase = phase,
            IsLatest = true,
            BloodPressureSystolic = input.BloodPressureSystolic,
            BloodPressureDiastolic = input.BloodPressureDiastolic,
            HeartRate = input.HeartRate,
            RespiratoryRate = input.RespiratoryRate,
            TemperatureCelsius = input.TemperatureCelsius,
            OxygenSaturation = input.OxygenSaturation,
            BloodGlucose = input.BloodGlucose,
            WeightKg = input.WeightKg,
            RecordedAt = Clock.Now
        });
        return Map(vitals);
    }

    public async Task<EncounterNoteDto> SaveEncounterNoteDraft(SaveEncounterNoteDraftInput input)
    {
        await _medAuthHelper.EnsureApprovedClinicianAsync(GetCurrentUserId());
        var visit = await EnsureAccessibleVisitAsync(input.VisitId, null);
        EnsureVisitIsEditable(visit);
        var symptom = (await _symptomRepository.GetAllListAsync(x => x.VisitId == visit.Id)).OrderByDescending(x => x.Id).FirstOrDefault();
        var note = await GetOrCreateEncounterNoteAsync(visit, symptom);
        EnsureEncounterNoteIsEditable(note);
        if (input.Subjective != null) note.Subjective = SanitizeSection(input.Subjective);
        if (input.Objective != null) note.Objective = SanitizeSection(input.Objective);
        if (input.Assessment != null) note.Assessment = SanitizeSection(input.Assessment);
        if (input.Plan != null) note.Plan = SanitizeSection(input.Plan);
        if (input.ClinicianTimelineSummary != null) note.ClinicianTimelineSummary = SanitizeTimelineSummary(input.ClinicianTimelineSummary);
        if (input.PatientTimelineSummary != null) note.PatientTimelineSummary = SanitizeTimelineSummary(input.PatientTimelineSummary);
        note.Status = MedPatientIntakeConstants.EncounterNoteStatusDraft;
        await _noteRepository.UpdateAsync(note);
        return Map(note);
    }

    public async Task<ConsultationTranscriptDto> AttachConsultationTranscript(AttachConsultationTranscriptInput input)
    {
        await _medAuthHelper.EnsureApprovedClinicianAsync(GetCurrentUserId());
        var visit = await EnsureAccessibleVisitAsync(input.VisitId, null);
        EnsureVisitIsEditable(visit);
        var symptom = (await _symptomRepository.GetAllListAsync(x => x.VisitId == visit.Id)).OrderByDescending(x => x.Id).FirstOrDefault();
        var note = await GetOrCreateEncounterNoteAsync(visit, symptom);
        EnsureEncounterNoteIsEditable(note);
        if (string.IsNullOrWhiteSpace(input.RawTranscriptText))
            throw new UserFriendlyException("Transcript text is required.");

        var transcript = await _transcriptRepository.InsertAsync(new ConsultationTranscript
        {
            EncounterNoteId = note.Id,
            CapturedByClinicianUserId = GetCurrentUserId(),
            InputMode = NormalizeTranscriptInputMode(input.InputMode),
            RawTranscriptText = input.RawTranscriptText.Trim(),
            TranslatedTranscriptText = string.IsNullOrWhiteSpace(input.TranslatedTranscriptText) ? null : input.TranslatedTranscriptText.Trim(),
            LanguageDetected = string.IsNullOrWhiteSpace(input.LanguageDetected) ? null : input.LanguageDetected.Trim(),
            CapturedAt = Clock.Now
        });
        return Map(transcript);
    }

    public async Task<ConsultationAiDraftDto> GenerateSubjectiveDraft(GenerateConsultationDraftInput input)
    {
        await _medAuthHelper.EnsureApprovedClinicianAsync(GetCurrentUserId());
        var visit = await EnsureAccessibleVisitAsync(input.VisitId, null);
        EnsureVisitIsEditable(visit);
        var symptom = (await _symptomRepository.GetAllListAsync(x => x.VisitId == visit.Id)).OrderByDescending(x => x.Id).FirstOrDefault();
        var note = await GetOrCreateEncounterNoteAsync(visit, symptom);
        EnsureEncounterNoteIsEditable(note);
        var context = await BuildDraftContextAsync(visit, note, symptom);
        var draft = await _consultationDraftGenerator.GenerateSubjectiveDraftAsync(context);

        return new ConsultationAiDraftDto
        {
            VisitId = visit.Id,
            EncounterNoteId = note.Id,
            Source = draft.Source,
            GeneratedAt = Clock.Now,
            Subjective = draft.Subjective,
            Summary = draft.Summary
        };
    }

    public async Task<ConsultationAiDraftDto> GenerateAssessmentPlanDraft(GenerateConsultationDraftInput input)
    {
        await _medAuthHelper.EnsureApprovedClinicianAsync(GetCurrentUserId());
        var visit = await EnsureAccessibleVisitAsync(input.VisitId, null);
        EnsureVisitIsEditable(visit);
        var symptom = (await _symptomRepository.GetAllListAsync(x => x.VisitId == visit.Id)).OrderByDescending(x => x.Id).FirstOrDefault();
        var note = await GetOrCreateEncounterNoteAsync(visit, symptom);
        EnsureEncounterNoteIsEditable(note);
        var context = await BuildDraftContextAsync(visit, note, symptom);
        if (string.IsNullOrWhiteSpace(context.CurrentSubjective) && string.IsNullOrWhiteSpace(context.IntakeSubjective))
            throw new UserFriendlyException("Add or confirm subjective information before generating assessment and plan.");

        if (string.IsNullOrWhiteSpace(context.CurrentObjective) && string.IsNullOrWhiteSpace(context.LatestVitalsSummary))
            throw new UserFriendlyException("Record objective findings or vitals before generating assessment and plan.");

        var draft = await _consultationDraftGenerator.GenerateAssessmentPlanDraftAsync(context);
        return new ConsultationAiDraftDto
        {
            VisitId = visit.Id,
            EncounterNoteId = note.Id,
            Source = draft.Source,
            GeneratedAt = Clock.Now,
            Assessment = draft.Assessment,
            Plan = draft.Plan,
            Summary = draft.Summary
        };
    }

    public async Task<EncounterNoteDto> FinalizeEncounterNote(FinalizeEncounterNoteInput input)
    {
        await _medAuthHelper.EnsureApprovedClinicianAsync(GetCurrentUserId());
        var visit = await EnsureAccessibleVisitAsync(input.VisitId, null);
        EnsureVisitIsEditable(visit);
        var note = (await _noteRepository.GetAllListAsync(x => x.VisitId == visit.Id)).OrderByDescending(x => x.Id).FirstOrDefault();
        if (note == null)
            throw new UserFriendlyException("Encounter note was not found.");
        EnsureEncounterNoteIsEditable(note);
        var latestVitals = (await _vitalsRepository.GetAllListAsync(x => x.VisitId == visit.Id && x.IsLatest)).OrderByDescending(x => x.RecordedAt).FirstOrDefault();
        if (string.IsNullOrWhiteSpace(note.Subjective))
            throw new UserFriendlyException("Subjective must be completed before finalizing the note.");
        if (string.IsNullOrWhiteSpace(note.Objective) && latestVitals == null)
            throw new UserFriendlyException("Add objective findings or save consultation vitals before finalizing the note.");
        if (string.IsNullOrWhiteSpace(note.Assessment))
            throw new UserFriendlyException("Assessment must be completed before finalizing the note.");
        if (string.IsNullOrWhiteSpace(note.Plan))
            throw new UserFriendlyException("Plan must be completed before finalizing the note.");

        note.ClinicianTimelineSummary = SanitizeTimelineSummary(input.ClinicianTimelineSummary);
        note.PatientTimelineSummary = SanitizeTimelineSummary(input.PatientTimelineSummary);
        if (string.IsNullOrWhiteSpace(note.ClinicianTimelineSummary))
            throw new UserFriendlyException("Clinician timeline summary must be completed before finalizing the note.");
        if (string.IsNullOrWhiteSpace(note.PatientTimelineSummary))
            throw new UserFriendlyException("Patient timeline summary must be completed before finalizing the note.");

        note.Status = MedPatientIntakeConstants.EncounterNoteStatusFinalized;
        note.FinalizedAt = Clock.Now;
        await _noteRepository.UpdateAsync(note);
        return Map(note);
    }

    private async Task<Visit> EnsureAccessibleVisitAsync(long visitId, long? queueTicketId)
    {
        var visit = await _visitRepository.GetAsync(visitId);
        if (visit.AssignedClinicianUserId.HasValue &&
            visit.AssignedClinicianUserId != GetCurrentUserId() &&
            !_medAuthHelper.IsClinicianApprovalBypassEnabled())
        {
            throw new Abp.Authorization.AbpAuthorizationException("This visit is assigned to another clinician.");
        }
        if (queueTicketId.HasValue)
        {
            var queue = await _queueRepository.GetAsync(queueTicketId.Value);
            if (queue.VisitId != visit.Id)
                throw new UserFriendlyException("Queue ticket does not match the visit.");
        }
        return visit;
    }

    private async Task<ConsultationDraftContext> BuildDraftContextAsync(Visit visit, EncounterNote note, SymptomIntake symptom)
    {
        var latestVitals = (await _vitalsRepository.GetAllListAsync(x => x.VisitId == visit.Id && x.IsLatest)).OrderByDescending(x => x.RecordedAt).FirstOrDefault();
        var triage = (await _triageRepository.GetAllListAsync(x => x.VisitId == visit.Id)).OrderByDescending(x => x.Id).FirstOrDefault();
        var transcripts = (await _transcriptRepository.GetAllListAsync(x => x.EncounterNoteId == note.Id))
            .OrderByDescending(x => x.CapturedAt)
            .Take(5)
            .ToList();
        var guidance = _consultationPathwayGuidanceResolver.Resolve(visit.PathwayKey, symptom?.FreeTextComplaint);

        return new ConsultationDraftContext
        {
            PathwayId = guidance.PathwayId,
            PathwayName = guidance.PathwayName,
            ChiefComplaint = symptom?.FreeTextComplaint ?? string.Empty,
            IntakeSubjective = note.IntakeSubjective ?? symptom?.SubjectiveSummary ?? string.Empty,
            CurrentSubjective = note.Subjective ?? string.Empty,
            CurrentObjective = note.Objective ?? string.Empty,
            CurrentAssessment = note.Assessment ?? string.Empty,
            CurrentPlan = note.Plan ?? string.Empty,
            UrgencyLevel = triage?.UrgencyLevel ?? string.Empty,
            TriageExplanation = triage?.Explanation ?? string.Empty,
            LatestVitalsSummary = BuildVitalsSummary(latestVitals),
            PathwayAssessmentHints = guidance.PathwayAssessmentHints,
            PathwayPlanHints = guidance.PathwayPlanHints,
            ObjectiveFocusHints = guidance.ObjectiveFocusHints,
            ApcReferenceLinks = guidance.ApcReferenceLinks,
            TranscriptSegments = transcripts.Select(item => item.RawTranscriptText).Where(item => !string.IsNullOrWhiteSpace(item)).ToList()
        };
    }

    private async Task<EncounterNote> GetOrCreateEncounterNoteAsync(Visit visit, SymptomIntake symptom)
    {
        var note = (await _noteRepository.GetAllListAsync(x => x.VisitId == visit.Id)).OrderByDescending(x => x.Id).FirstOrDefault();
        if (note != null)
        {
            if (string.IsNullOrWhiteSpace(note.IntakeSubjective) && !string.IsNullOrWhiteSpace(symptom?.SubjectiveSummary))
            {
                note.IntakeSubjective = symptom.SubjectiveSummary.Trim();
                if (string.IsNullOrWhiteSpace(note.Subjective))
                    note.Subjective = note.IntakeSubjective;

                await _noteRepository.UpdateAsync(note);
                await CurrentUnitOfWork.SaveChangesAsync();
            }

            return note;
        }

        note = await _noteRepository.InsertAsync(new EncounterNote
        {
            VisitId = visit.Id,
            CreatedByClinicianUserId = GetCurrentUserId(),
            IntakeSubjective = symptom?.SubjectiveSummary?.Trim() ?? string.Empty,
            Subjective = symptom?.SubjectiveSummary?.Trim() ?? string.Empty,
            Status = MedPatientIntakeConstants.EncounterNoteStatusDraft
        });
        visit.AssignedClinicianUserId = GetCurrentUserId();
        await _visitRepository.UpdateAsync(visit);
        await CurrentUnitOfWork.SaveChangesAsync();
        return note;
    }

    private static void EnsureVisitIsEditable(Visit visit)
    {
        if (string.Equals(visit.Status, MedPatientIntakeConstants.VisitStatusCompleted, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(visit.Status, MedPatientIntakeConstants.VisitStatusCancelled, StringComparison.OrdinalIgnoreCase))
        {
            throw new UserFriendlyException("This visit is no longer editable.");
        }
    }

    private static void EnsureEncounterNoteIsEditable(EncounterNote note)
    {
        if (string.Equals(note.Status, MedPatientIntakeConstants.EncounterNoteStatusFinalized, StringComparison.OrdinalIgnoreCase))
            throw new UserFriendlyException("This encounter note is finalized and cannot be edited.");
    }

    private static string SanitizeSection(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return string.Empty;

        var text = value.Trim();
        const int maxLength = 8000;
        return text.Length <= maxLength ? text : text[..maxLength];
    }

    private static string SanitizeTimelineSummary(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return string.Empty;

        var text = value.Trim();
        return text.Length <= EncounterNote.MaxTimelineSummaryLength
            ? text
            : text[..EncounterNote.MaxTimelineSummaryLength];
    }

    private static string NormalizeVitalPhase(string phase)
    {
        if (string.IsNullOrWhiteSpace(phase))
            return MedPatientIntakeConstants.VitalSignsPhaseConsultation;

        var value = phase.Trim();
        return value.Equals(MedPatientIntakeConstants.VitalSignsPhaseTriage, StringComparison.OrdinalIgnoreCase)
            ? MedPatientIntakeConstants.VitalSignsPhaseTriage
            : MedPatientIntakeConstants.VitalSignsPhaseConsultation;
    }

    private static string NormalizeTranscriptInputMode(string inputMode)
    {
        if (string.IsNullOrWhiteSpace(inputMode))
            return MedPatientIntakeConstants.TranscriptInputModeTyped;

        var value = inputMode.Trim();
        return value.Equals(MedPatientIntakeConstants.TranscriptInputModeAudioUpload, StringComparison.OrdinalIgnoreCase)
            ? MedPatientIntakeConstants.TranscriptInputModeAudioUpload
            : MedPatientIntakeConstants.TranscriptInputModeTyped;
    }

    private static string BuildVitalsSummary(VitalSigns vitals)
    {
        if (vitals == null)
            return string.Empty;

        var values = new List<string>();
        if (vitals.BloodPressureSystolic.HasValue || vitals.BloodPressureDiastolic.HasValue)
            values.Add($"BP {vitals.BloodPressureSystolic}/{vitals.BloodPressureDiastolic}");
        if (vitals.HeartRate.HasValue) values.Add($"HR {vitals.HeartRate}");
        if (vitals.RespiratoryRate.HasValue) values.Add($"RR {vitals.RespiratoryRate}");
        if (vitals.TemperatureCelsius.HasValue) values.Add($"Temp {vitals.TemperatureCelsius} C");
        if (vitals.OxygenSaturation.HasValue) values.Add($"SpO2 {vitals.OxygenSaturation}%");
        if (vitals.BloodGlucose.HasValue) values.Add($"Glucose {vitals.BloodGlucose}");
        if (vitals.WeightKg.HasValue) values.Add($"Weight {vitals.WeightKg} kg");
        return string.Join(", ", values);
    }

    private static EncounterNoteDto Map(EncounterNote note) => new()
    {
        Id = note.Id,
        VisitId = note.VisitId,
        IntakeSubjective = note.IntakeSubjective,
        Subjective = note.Subjective,
        Objective = note.Objective,
        Assessment = note.Assessment,
        Plan = note.Plan,
        ClinicianTimelineSummary = note.ClinicianTimelineSummary,
        PatientTimelineSummary = note.PatientTimelineSummary,
        Status = note.Status,
        FinalizedAt = note.FinalizedAt
    };

    private static ConsultationVitalSignsDto Map(VitalSigns vitals) => new()
    {
        Id = vitals.Id,
        VisitId = vitals.VisitId,
        Phase = vitals.Phase,
        IsLatest = vitals.IsLatest,
        BloodPressureSystolic = vitals.BloodPressureSystolic,
        BloodPressureDiastolic = vitals.BloodPressureDiastolic,
        HeartRate = vitals.HeartRate,
        RespiratoryRate = vitals.RespiratoryRate,
        TemperatureCelsius = vitals.TemperatureCelsius,
        OxygenSaturation = vitals.OxygenSaturation,
        BloodGlucose = vitals.BloodGlucose,
        WeightKg = vitals.WeightKg,
        RecordedAt = vitals.RecordedAt
    };

    private static ConsultationTranscriptDto Map(ConsultationTranscript transcript) => new()
    {
        Id = transcript.Id,
        EncounterNoteId = transcript.EncounterNoteId,
        InputMode = transcript.InputMode,
        RawTranscriptText = transcript.RawTranscriptText,
        TranslatedTranscriptText = transcript.TranslatedTranscriptText,
        LanguageDetected = transcript.LanguageDetected,
        CapturedAt = transcript.CapturedAt
    };

    private long GetCurrentUserId()
    {
        if (!AbpSession.UserId.HasValue)
            throw new UserFriendlyException("You must be signed in to continue.");
        return AbpSession.UserId.Value;
    }
}
