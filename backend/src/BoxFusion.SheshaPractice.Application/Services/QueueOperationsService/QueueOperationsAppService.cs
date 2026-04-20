using Abp.Domain.Repositories;
using Abp.Timing;
using Abp.UI;
using BoxFusion.SheshaPractice.Common.Services.QueueOperationsService.DTO;
using BoxFusion.SheshaPractice.Common.Services.Shared;
using BoxFusion.SheshaPractice.Domain.Domain;
using BoxFusion.SheshaPractice.Domain.Enums;
using Microsoft.Extensions.Configuration;
using Newtonsoft.Json;
using Shesha;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace BoxFusion.SheshaPractice.Common.Services.QueueOperationsService;

public class QueueOperationsAppService : SheshaAppServiceBase, IQueueOperationsAppService
{
    private readonly IRepository<QueueTicket, long> _queueRepository;
    private readonly IRepository<QueueEvent, long> _queueEventRepository;
    private readonly IRepository<TriageAssessment, long> _triageRepository;
    private readonly IRepository<SymptomIntake, long> _symptomRepository;
    private readonly IRepository<Visit, long> _visitRepository;
    private readonly IRepository<EncounterNote, long> _noteRepository;
    private readonly IRepository<ClinicianFacilityAssignment, long> _assignmentRepository;
    private readonly MedAuthHelper _medAuthHelper;
    private readonly IConfiguration _configuration;

    public QueueOperationsAppService(
        IRepository<QueueTicket, long> queueRepository,
        IRepository<QueueEvent, long> queueEventRepository,
        IRepository<TriageAssessment, long> triageRepository,
        IRepository<SymptomIntake, long> symptomRepository,
        IRepository<Visit, long> visitRepository,
        IRepository<EncounterNote, long> noteRepository,
        IRepository<ClinicianFacilityAssignment, long> assignmentRepository,
        MedAuthHelper medAuthHelper,
        IConfiguration configuration)
    {
        _queueRepository = queueRepository;
        _queueEventRepository = queueEventRepository;
        _triageRepository = triageRepository;
        _symptomRepository = symptomRepository;
        _visitRepository = visitRepository;
        _noteRepository = noteRepository;
        _assignmentRepository = assignmentRepository;
        _medAuthHelper = medAuthHelper;
        _configuration = configuration;
    }

    public async Task<ClinicianQueueDashboardDto> GetClinicianQueue(GetClinicianQueueInput input)
    {
        var clinicianId = GetCurrentUserId();
        await _medAuthHelper.EnsureApprovedClinicianAsync(clinicianId);
        var facilityId = await GetCurrentFacilityIdAsync(clinicianId, input.FacilityId);
        var tickets = (await _queueRepository.GetAllListAsync(x => x.IsActive && x.FacilityId == facilityId)).ToList();
        var visitIds = tickets.Select(ticket => ticket.VisitId).Distinct().ToHashSet();
        var triageIds = tickets.Select(ticket => ticket.TriageAssessmentId).Distinct().ToHashSet();
        var triage = triageIds.Count == 0
            ? new List<TriageAssessment>()
            : await _triageRepository.GetAllListAsync(x => triageIds.Contains(x.Id));
        var visits = visitIds.Count == 0
            ? new List<Visit>()
            : await _visitRepository.GetAllListAsync(x => visitIds.Contains(x.Id));

        var items = tickets.Select(ticket =>
        {
            var visit = visits.FirstOrDefault(x => x.Id == ticket.VisitId);
            var triageAssessment = triage.FirstOrDefault(x => x.Id == ticket.TriageAssessmentId);
            return new ClinicianQueueItemDto
            {
                QueueTicketId = ticket.Id,
                VisitId = ticket.VisitId,
                PatientUserId = visit?.PatientUserId ?? 0,
                PatientName = $"Patient {visit?.PatientUserId ?? 0}",
                QueueNumber = ticket.QueueNumber,
                QueueStatus = ticket.QueueStatus,
                CurrentStage = ticket.CurrentStage,
                UrgencyLevel = triageAssessment?.UrgencyLevel ?? "Routine",
                PriorityScore = triageAssessment?.PriorityScore ?? 0,
                EnteredQueueAt = ticket.EnteredQueueAt,
                WaitingMinutes = (int)Math.Max(0, (Clock.Now - ticket.EnteredQueueAt).TotalMinutes),
                IsActive = ticket.IsActive
            };
        });

        if (!string.IsNullOrWhiteSpace(input.SearchText))
        {
            var search = input.SearchText.Trim();
            items = items.Where(x => x.PatientName.Contains(search, StringComparison.OrdinalIgnoreCase) || x.QueueNumber.ToString().Contains(search, StringComparison.OrdinalIgnoreCase));
        }

        if (input.UrgencyLevels?.Count > 0)
        {
            var urgencySet = input.UrgencyLevels.Select(x => x.ToLowerInvariant()).ToHashSet();
            items = items.Where(x => urgencySet.Contains((x.UrgencyLevel ?? string.Empty).ToLowerInvariant()));
        }

        if (input.QueueStatuses?.Count > 0)
        {
            var statusSet = input.QueueStatuses.Select(x => x.ToLowerInvariant()).ToHashSet();
            items = items.Where(x => statusSet.Contains((x.QueueStatus ?? string.Empty).ToLowerInvariant()));
        }

        var ordered = items.OrderBy(x => GetUrgencyRank(x.UrgencyLevel)).ThenByDescending(x => x.PriorityScore).ThenBy(x => x.EnteredQueueAt).ToList();
        var paged = ordered.Skip(input.SkipCount).Take(input.MaxResultCount <= 0 ? 50 : input.MaxResultCount).ToList();
        return new ClinicianQueueDashboardDto
        {
            TotalCount = ordered.Count,
            Items = paged,
            Summary = new ClinicianQueueSummaryDto
            {
                WaitingCount = ordered.Count(x => x.QueueStatus == MedPatientIntakeConstants.QueueStatusWaiting),
                AverageWaitingMinutes = ordered.Count == 0 ? 0 : (int)Math.Round(ordered.Average(x => x.WaitingMinutes)),
                UrgentCount = ordered.Count(x => x.UrgencyLevel == "Urgent"),
                SeenTodayCount = ordered.Count(x => x.QueueStatus == MedPatientIntakeConstants.QueueStatusCompleted && x.EnteredQueueAt.Date == Clock.Now.Date),
                CalledCount = ordered.Count(x => x.QueueStatus == MedPatientIntakeConstants.QueueStatusCalled),
                InConsultationCount = ordered.Count(x => x.QueueStatus == MedPatientIntakeConstants.QueueStatusInConsultation)
            }
        };
    }

    public async Task<ClinicianQueueReviewDto> GetQueueTicketForReview(GetQueueTicketForReviewInput input)
    {
        var clinicianId = GetCurrentUserId();
        await _medAuthHelper.EnsureApprovedClinicianAsync(clinicianId);
        var queue = await _queueRepository.GetAsync(input.Id);
        await EnsureQueueTicketFacilityAccessAsync(clinicianId, queue, input.FacilityId);

        var visit = await _visitRepository.GetAsync(queue.VisitId);
        var triage = await _triageRepository.GetAsync(queue.TriageAssessmentId);
        var intake = (await _symptomRepository.GetAllListAsync(x => x.VisitId == visit.Id)).OrderByDescending(x => x.Id).FirstOrDefault();
        var selectedSymptoms = MedJsonHelper.DeserializeStringList(intake?.SelectedSymptoms);
        var extractedSymptoms = MedJsonHelper.DeserializeStringList(intake?.ExtractedPrimarySymptoms);
        var redFlags = MedJsonHelper.DeserializeStringList(triage.RedFlagsDetected);
        var followUpAnswers = DeserializeAnswerDictionary(intake?.FollowUpAnswersJson);
        var reasoning = redFlags.Select(x => $"Red flag: {x}").Prepend(triage.Explanation).ToList();
        var chiefComplaint = BuildChiefComplaint(intake?.FreeTextComplaint, selectedSymptoms, extractedSymptoms, followUpAnswers);
        var clinicianSummary = await BuildClinicianSummaryAsync(
            chiefComplaint,
            selectedSymptoms,
            extractedSymptoms,
            followUpAnswers,
            triage.UrgencyLevel,
            triage.Explanation,
            reasoning);

        return new ClinicianQueueReviewDto
        {
            QueueTicketId = queue.Id,
            VisitId = visit.Id,
            PatientUserId = visit.PatientUserId,
            PatientName = $"Patient {visit.PatientUserId}",
            QueueNumber = queue.QueueNumber,
            QueueStatus = queue.QueueStatus,
            CurrentStage = queue.CurrentStage,
            EnteredQueueAt = queue.EnteredQueueAt,
            WaitingMinutes = (int)Math.Max(0, (Clock.Now - queue.EnteredQueueAt).TotalMinutes),
            UrgencyLevel = triage.UrgencyLevel,
            PriorityScore = triage.PriorityScore,
            TriageExplanation = triage.Explanation,
            RedFlags = redFlags,
            Reasoning = reasoning,
            ChiefComplaint = string.IsNullOrWhiteSpace(chiefComplaint) ? "No chief complaint captured." : chiefComplaint,
            SelectedSymptoms = selectedSymptoms,
            ExtractedPrimarySymptoms = extractedSymptoms,
            SubjectiveSummary = intake?.SubjectiveSummary ?? string.Empty,
            ClinicianSummary = clinicianSummary,
            ConsultationPath = $"/clinician/consultation?visitId={visit.Id}&queueTicketId={queue.Id}",
            PatientHistoryPath = $"/clinician/history?patientUserId={visit.PatientUserId}&visitId={visit.Id}"
        };
    }

    public async Task<UpdateQueueTicketStatusOutput> UpdateQueueTicketStatus(UpdateQueueTicketStatusInput input)
    {
        var clinicianId = GetCurrentUserId();
        await _medAuthHelper.EnsureApprovedClinicianAsync(clinicianId);
        var queue = await _queueRepository.GetAsync(input.QueueTicketId);
        await EnsureQueueTicketFacilityAccessAsync(clinicianId, queue, input.FacilityId);

        var oldStatus = queue.QueueStatus;
        var newStatus = NormalizeQueueStatus(input.NewStatus);
        ValidateTransition(oldStatus, newStatus);
        var visit = await _visitRepository.GetAsync(queue.VisitId);

        if (newStatus == MedPatientIntakeConstants.QueueStatusCompleted)
        {
            var note = (await _noteRepository.GetAllListAsync(x => x.VisitId == queue.VisitId)).OrderByDescending(x => x.Id).FirstOrDefault();
            if (note == null || note.Status != MedPatientIntakeConstants.EncounterNoteStatusFinalized)
                throw new UserFriendlyException("A finalized encounter note is required before queue completion.");
        }

        queue.QueueStatus = newStatus;
        queue.CurrentStage = GetStageLabelForStatus(newStatus);
        queue.LastStatusChangedAt = Clock.Now;
        queue.CurrentClinicianUserId = clinicianId;

        if (newStatus == MedPatientIntakeConstants.QueueStatusCalled)
            queue.CalledAt ??= Clock.Now;
        if (newStatus == MedPatientIntakeConstants.QueueStatusInConsultation)
        {
            queue.ConsultationStartedAt ??= Clock.Now;
            queue.ConsultationStartedByClinicianUserId ??= clinicianId;
            visit.AssignedClinicianUserId ??= clinicianId;
        }
        if (newStatus == MedPatientIntakeConstants.QueueStatusCompleted)
        {
            queue.CompletedAt = Clock.Now;
            queue.IsActive = false;
        }
        if (newStatus == MedPatientIntakeConstants.QueueStatusCancelled)
        {
            queue.CancelledAt = Clock.Now;
            queue.IsActive = false;
        }

        visit.Status = GetVisitStatusForQueueStatus(newStatus);
        await _visitRepository.UpdateAsync(visit);

        await _queueRepository.UpdateAsync(queue);
        await _queueEventRepository.InsertAsync(new QueueEvent
        {
            QueueTicketId = queue.Id,
            EventType = newStatus == MedPatientIntakeConstants.QueueStatusInConsultation ? MedPatientIntakeConstants.QueueEventConsultationStarted : MedPatientIntakeConstants.QueueEventStatusChanged,
            OldStatus = oldStatus,
            NewStatus = newStatus,
            ChangedByClinicianUserId = clinicianId,
            Notes = string.IsNullOrWhiteSpace(input.Note)
                ? $"Queue status changed from '{oldStatus}' to '{newStatus}'."
                : input.Note.Trim(),
            EventAt = Clock.Now
        });
        await CurrentUnitOfWork.SaveChangesAsync();

        return new UpdateQueueTicketStatusOutput
        {
            QueueTicketId = queue.Id,
            OldStatus = oldStatus,
            NewStatus = queue.QueueStatus,
            CurrentStage = queue.CurrentStage,
            ChangedAt = queue.LastStatusChangedAt,
            VisitId = visit.Id,
            PatientUserId = visit.PatientUserId
        };
    }

    public async Task<OverrideQueueTicketUrgencyOutput> OverrideQueueTicketUrgency(OverrideQueueTicketUrgencyInput input)
    {
        var clinicianId = GetCurrentUserId();
        await _medAuthHelper.EnsureApprovedClinicianAsync(clinicianId);
        var queue = await _queueRepository.GetAsync(input.QueueTicketId);
        await EnsureQueueTicketFacilityAccessAsync(clinicianId, queue, input.FacilityId);

        var triage = await _triageRepository.GetAsync(queue.TriageAssessmentId);
        var previousUrgencyLevel = triage.UrgencyLevel;
        var urgencyLevel = NormalizeUrgencyLevel(input.UrgencyLevel);
        triage.UrgencyLevel = urgencyLevel;
        triage.PriorityScore = GetPriorityScoreForUrgency(urgencyLevel, triage.PriorityScore);
        triage.Explanation = string.IsNullOrWhiteSpace(input.Note)
            ? $"Urgency overridden by clinician to {urgencyLevel}."
            : $"{triage.Explanation} Override: {input.Note.Trim()}".Trim();
        await _triageRepository.UpdateAsync(triage);
        await _queueEventRepository.InsertAsync(new QueueEvent
        {
            QueueTicketId = queue.Id,
            EventType = MedPatientIntakeConstants.QueueEventStatusChanged,
            OldStatus = queue.QueueStatus,
            NewStatus = queue.QueueStatus,
            ChangedByClinicianUserId = clinicianId,
            Notes = string.IsNullOrWhiteSpace(input.Note)
                ? $"Urgency overridden from '{previousUrgencyLevel}' to '{urgencyLevel}'."
                : $"Urgency overridden from '{previousUrgencyLevel}' to '{urgencyLevel}'. {input.Note.Trim()}",
            EventAt = Clock.Now
        });
        await CurrentUnitOfWork.SaveChangesAsync();
        var visit = await _visitRepository.GetAsync(queue.VisitId);
        return new OverrideQueueTicketUrgencyOutput
        {
            QueueTicketId = queue.Id,
            VisitId = queue.VisitId,
            PatientUserId = visit.PatientUserId,
            PreviousUrgencyLevel = previousUrgencyLevel,
            UrgencyLevel = triage.UrgencyLevel,
            PriorityScore = triage.PriorityScore
        };
    }

    private async Task<int> GetCurrentFacilityIdAsync(long clinicianId, int? selectedFacilityId = null)
    {
        var assignment = (await _assignmentRepository.GetAllListAsync(x => x.ClinicianUserId == clinicianId && x.IsActive)).OrderByDescending(x => x.AssignedAt).FirstOrDefault();
        if (assignment != null)
            return assignment.FacilityId;

        if (selectedFacilityId.HasValue && selectedFacilityId.Value > 0)
            return selectedFacilityId.Value;

        throw new UserFriendlyException("Select a facility before viewing the queue.");
    }

    private async Task EnsureQueueTicketFacilityAccessAsync(long clinicianId, QueueTicket queue, int? selectedFacilityId = null)
    {
        var assignment = (await _assignmentRepository.GetAllListAsync(x => x.ClinicianUserId == clinicianId && x.IsActive)).OrderByDescending(x => x.AssignedAt).FirstOrDefault();
        if (assignment != null && queue.FacilityId != assignment.FacilityId)
            throw new UserFriendlyException("Queue ticket was not found in your facility context.");

        if (assignment == null && selectedFacilityId.HasValue && selectedFacilityId.Value > 0 && queue.FacilityId != selectedFacilityId.Value)
            throw new UserFriendlyException("Queue ticket was not found in your selected facility context.");
    }

    private async Task<string> BuildClinicianSummaryAsync(
        string chiefComplaint,
        IReadOnlyList<string> selectedSymptoms,
        IReadOnlyList<string> extractedPrimarySymptoms,
        IReadOnlyDictionary<string, object> followUpAnswers,
        string urgencyLevel,
        string triageExplanation,
        IReadOnlyList<string> reasoning)
    {
        var followUpHighlights = BuildFollowUpHighlights(followUpAnswers);
        var fallbackSummary = BuildDeterministicClinicianSummary(
            chiefComplaint,
            selectedSymptoms,
            extractedPrimarySymptoms,
            followUpHighlights,
            urgencyLevel,
            triageExplanation,
            reasoning);

        if (!IsMedStreamAiEnabled())
            return fallbackSummary;

        var apiKey = GetAiSetting("ApiKey");
        if (string.IsNullOrWhiteSpace(apiKey))
            return fallbackSummary;

        var endpoint = (GetAiSetting("BaseUrl") ?? "https://api.openai.com/v1").TrimEnd('/') + "/chat/completions";
        var model = GetAiSetting("Model") ?? "gpt-4o-mini";

        using var httpClient = new HttpClient();
        httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);

        var payload = new
        {
            model,
            temperature = 0.1,
            response_format = new { type = "json_object" },
            messages = new object[]
            {
                new
                {
                    role = "system",
                    content = "Write a concise clinician-facing intake summary. Return JSON only with key summary. Mention the main complaint, key symptoms, relevant positives, and urgent context. Do not diagnose. Keep it to 2-4 short sentences."
                },
                new
                {
                    role = "user",
                    content = JsonConvert.SerializeObject(new
                    {
                        chiefComplaint,
                        selectedSymptoms,
                        extractedPrimarySymptoms,
                        followUpHighlights,
                        urgencyLevel,
                        triageExplanation,
                        reasoning
                    })
                }
            }
        };

        try
        {
            using var content = new StringContent(JsonConvert.SerializeObject(payload), Encoding.UTF8, "application/json");
            using var response = await httpClient.PostAsync(endpoint, content);
            if (!response.IsSuccessStatusCode)
                return fallbackSummary;

            var responseJson = await response.Content.ReadAsStringAsync();
            using var document = JsonDocument.Parse(responseJson);
            var completionContent = document.RootElement
                .GetProperty("choices")[0]
                .GetProperty("message")
                .GetProperty("content")
                .GetString();
            if (string.IsNullOrWhiteSpace(completionContent))
                return fallbackSummary;

            using var summaryDocument = JsonDocument.Parse(completionContent);
            if (!summaryDocument.RootElement.TryGetProperty("summary", out var summaryElement))
                return fallbackSummary;

            var summary = summaryElement.GetString()?.Trim();
            return string.IsNullOrWhiteSpace(summary) ? fallbackSummary : summary;
        }
        catch
        {
            return fallbackSummary;
        }
    }

    private static string BuildDeterministicClinicianSummary(
        string chiefComplaint,
        IReadOnlyList<string> selectedSymptoms,
        IReadOnlyList<string> extractedPrimarySymptoms,
        IReadOnlyList<string> followUpHighlights,
        string urgencyLevel,
        string triageExplanation,
        IReadOnlyList<string> reasoning)
    {
        var summaryParts = new List<string>();
        if (!string.IsNullOrWhiteSpace(chiefComplaint))
            summaryParts.Add($"Primary concern: {chiefComplaint.Trim()}.");

        var symptomSource = selectedSymptoms.Count > 0 ? selectedSymptoms : extractedPrimarySymptoms;
        if (symptomSource.Count > 0)
            summaryParts.Add($"Symptoms reported: {string.Join(", ", symptomSource)}.");

        if (followUpHighlights.Count > 0)
            summaryParts.Add($"Key positives: {string.Join("; ", followUpHighlights.Take(3))}.");

        if (!string.IsNullOrWhiteSpace(urgencyLevel))
            summaryParts.Add($"Triage category: {urgencyLevel}.");

        if (!string.IsNullOrWhiteSpace(triageExplanation))
            summaryParts.Add(triageExplanation.Trim().TrimEnd('.') + ".");
        else if (reasoning.Count > 0)
            summaryParts.Add($"Reasoning: {string.Join("; ", reasoning.Take(3))}.");

        return string.Join(" ", summaryParts.Where(item => !string.IsNullOrWhiteSpace(item))).Trim();
    }

    private static List<string> BuildFollowUpHighlights(IReadOnlyDictionary<string, object> followUpAnswers)
    {
        return followUpAnswers
            .Where(item => IsPositiveAnswer(item.Value))
            .Select(item => BuildReadableFollowUpHighlight(item.Key, item.Value))
            .Where(item => !string.IsNullOrWhiteSpace(item))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static string BuildReadableFollowUpHighlight(string key, object answer)
    {
        var label = GetAnswerLabel(key);
        if (answer is bool booleanValue)
            return booleanValue ? label : string.Empty;

        var formattedValue = FormatAnswerValue(answer);
        return string.IsNullOrWhiteSpace(formattedValue) ? string.Empty : $"{label}: {formattedValue}";
    }

    private static string BuildChiefComplaint(
        string freeTextComplaint,
        IReadOnlyList<string> selectedSymptoms,
        IReadOnlyList<string> extractedPrimarySymptoms,
        IReadOnlyDictionary<string, object> followUpAnswers)
    {
        if (!string.IsNullOrWhiteSpace(freeTextComplaint))
            return freeTextComplaint.Trim();

        if (TryGetStringAnswer(followUpAnswers, "mainConcern", out var mainConcern))
            return mainConcern;

        var firstSelectedSymptom = selectedSymptoms?.FirstOrDefault(item => !string.IsNullOrWhiteSpace(item));
        if (!string.IsNullOrWhiteSpace(firstSelectedSymptom))
            return firstSelectedSymptom.Trim();

        var firstExtractedSymptom = extractedPrimarySymptoms?.FirstOrDefault(item => !string.IsNullOrWhiteSpace(item));
        return !string.IsNullOrWhiteSpace(firstExtractedSymptom) ? firstExtractedSymptom.Trim() : string.Empty;
    }

    private static int GetUrgencyRank(string urgency)
    {
        return urgency == "Urgent" ? 0 : urgency == "Priority" ? 1 : 2;
    }

    private static string NormalizeQueueStatus(string queueStatus)
    {
        return queueStatus?.Trim().ToLowerInvariant() switch
        {
            MedPatientIntakeConstants.QueueStatusWaiting => MedPatientIntakeConstants.QueueStatusWaiting,
            MedPatientIntakeConstants.QueueStatusCalled => MedPatientIntakeConstants.QueueStatusCalled,
            MedPatientIntakeConstants.QueueStatusInConsultation => MedPatientIntakeConstants.QueueStatusInConsultation,
            MedPatientIntakeConstants.QueueStatusCompleted => MedPatientIntakeConstants.QueueStatusCompleted,
            MedPatientIntakeConstants.QueueStatusCancelled => MedPatientIntakeConstants.QueueStatusCancelled,
            _ => throw new UserFriendlyException("Invalid queue status.")
        };
    }

    private static string GetStageLabelForStatus(string queueStatus)
    {
        return queueStatus.ToLowerInvariant() switch
        {
            MedPatientIntakeConstants.QueueStatusWaiting => "Waiting",
            MedPatientIntakeConstants.QueueStatusCalled => "Called",
            MedPatientIntakeConstants.QueueStatusInConsultation => "In Consultation",
            MedPatientIntakeConstants.QueueStatusCompleted => "Completed",
            MedPatientIntakeConstants.QueueStatusCancelled => "Cancelled",
            _ => "Waiting"
        };
    }

    private static string GetVisitStatusForQueueStatus(string queueStatus)
    {
        return queueStatus.ToLowerInvariant() switch
        {
            MedPatientIntakeConstants.QueueStatusInConsultation => MedPatientIntakeConstants.VisitStatusInConsultation,
            MedPatientIntakeConstants.QueueStatusCompleted => MedPatientIntakeConstants.VisitStatusCompleted,
            MedPatientIntakeConstants.QueueStatusCancelled => MedPatientIntakeConstants.VisitStatusCancelled,
            _ => MedPatientIntakeConstants.VisitStatusQueued
        };
    }

    private static string NormalizeUrgencyLevel(string urgencyLevel)
    {
        return urgencyLevel?.Trim().ToLowerInvariant() switch
        {
            "urgent" => "Urgent",
            "priority" => "Priority",
            "routine" => "Routine",
            _ => throw new UserFriendlyException("Urgency override must be Urgent, Priority, or Routine.")
        };
    }

    private static decimal GetPriorityScoreForUrgency(string urgencyLevel, decimal existingPriorityScore)
    {
        return urgencyLevel switch
        {
            "Urgent" => Math.Max(existingPriorityScore, 90m),
            "Priority" => Math.Clamp(existingPriorityScore, 60m, 89m),
            "Routine" => Math.Min(existingPriorityScore, 59m),
            _ => existingPriorityScore
        };
    }

    private static Dictionary<string, object> DeserializeAnswerDictionary(string serializedDictionary)
    {
        if (string.IsNullOrWhiteSpace(serializedDictionary))
            return new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);

        try
        {
            return JsonConvert.DeserializeObject<Dictionary<string, object>>(serializedDictionary)
                   ?? new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
        }
        catch
        {
            return new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
        }
    }

    private static bool TryGetStringAnswer(IReadOnlyDictionary<string, object> answers, string key, out string value)
    {
        value = string.Empty;
        if (answers == null || !answers.TryGetValue(key, out var answer) || answer == null)
            return false;

        value = FormatAnswerValue(answer);
        return !string.IsNullOrWhiteSpace(value);
    }

    private static bool IsPositiveAnswer(object answer)
    {
        if (answer == null)
            return false;

        if (answer is bool booleanValue)
            return booleanValue;

        var text = FormatAnswerValue(answer);
        return !string.IsNullOrWhiteSpace(text) &&
               !string.Equals(text, "false", StringComparison.OrdinalIgnoreCase) &&
               !string.Equals(text, "no", StringComparison.OrdinalIgnoreCase) &&
               !string.Equals(text, "none", StringComparison.OrdinalIgnoreCase);
    }

    private static string GetAnswerLabel(string key)
    {
        return key switch
        {
            "urgentSevereBreathing" => "Severe difficulty breathing reported",
            "urgentSevereChestPain" => "Severe chest pain reported",
            "urgentUncontrolledBleeding" => "Uncontrolled bleeding reported",
            "urgentCollapse" => "Collapse or blackout reported",
            "urgentConfusion" => "Confusion or reduced responsiveness reported",
            "hasDifficultyBreathing" => "Difficulty breathing reported",
            "hasChestPain" => "Chest pain reported",
            "hasFever" => "Fever reported",
            "hasSputum" => "Sputum/phlegm reported",
            "isCoughingBlood" => "Coughing up blood reported",
            "coughDurationWeeks" => "Cough duration in weeks",
            "mainConcern" => "Main concern",
            "dangerSigns" => "Danger signs",
            _ => HumanizeReasoningCode(key)
        };
    }

    private static string FormatAnswerValue(object answer)
    {
        if (answer == null)
            return string.Empty;

        if (answer is string stringValue)
            return stringValue.Trim();

        if (answer is IEnumerable<object> objectEnumerable && answer is not string)
        {
            return string.Join(", ", objectEnumerable
                .Select(item => Convert.ToString(item)?.Trim())
                .Where(item => !string.IsNullOrWhiteSpace(item)));
        }

        if (answer is IEnumerable enumerable && answer is not string)
        {
            var values = new List<string>();
            foreach (var item in enumerable)
            {
                var value = Convert.ToString(item)?.Trim();
                if (!string.IsNullOrWhiteSpace(value))
                    values.Add(value);
            }

            return string.Join(", ", values);
        }

        return Convert.ToString(answer)?.Trim() ?? string.Empty;
    }

    private static string HumanizeReasoningCode(string code)
    {
        if (string.IsNullOrWhiteSpace(code))
            return string.Empty;

        var normalized = code.Replace("_", " ").Replace("-", " ").Trim();
        return char.ToUpperInvariant(normalized[0]) + normalized[1..];
    }

    private bool IsMedStreamAiEnabled()
    {
        var configured = _configuration?["MedStream:Ai:Enabled"];
        return bool.TryParse(configured, out var enabled) && enabled;
    }

    private string GetAiSetting(string key)
    {
        return key switch
        {
            "ApiKey" => FirstNonEmpty(
                Environment.GetEnvironmentVariable("MEDSTREAM_AI_API_KEY"),
                Environment.GetEnvironmentVariable("OPENAI_API_KEY"),
                _configuration?["MedStream:Ai:ApiKey"],
                _configuration?["OpenAI:ApiKey"]),
            "BaseUrl" => FirstNonEmpty(
                Environment.GetEnvironmentVariable("MEDSTREAM_AI_BASE_URL"),
                _configuration?["MedStream:Ai:BaseUrl"],
                _configuration?["OpenAI:BaseUrl"]),
            "Model" => FirstNonEmpty(
                Environment.GetEnvironmentVariable("MEDSTREAM_AI_MODEL"),
                _configuration?["MedStream:Ai:Model"],
                _configuration?["OpenAI:Model"]),
            _ => null
        };
    }

    private static string FirstNonEmpty(params string[] values)
    {
        return values?.FirstOrDefault(value => !string.IsNullOrWhiteSpace(value)) ?? string.Empty;
    }

    private static void ValidateTransition(string oldStatus, string newStatus)
    {
        var allowed = oldStatus switch
        {
            MedPatientIntakeConstants.QueueStatusWaiting => new[] { MedPatientIntakeConstants.QueueStatusCalled, MedPatientIntakeConstants.QueueStatusInConsultation, MedPatientIntakeConstants.QueueStatusCancelled },
            MedPatientIntakeConstants.QueueStatusCalled => new[] { MedPatientIntakeConstants.QueueStatusWaiting, MedPatientIntakeConstants.QueueStatusInConsultation, MedPatientIntakeConstants.QueueStatusCancelled },
            MedPatientIntakeConstants.QueueStatusInConsultation => new[] { MedPatientIntakeConstants.QueueStatusCompleted, MedPatientIntakeConstants.QueueStatusCancelled },
            _ => Array.Empty<string>()
        };

        if (!allowed.Contains(newStatus))
            throw new UserFriendlyException("Invalid queue status transition.");
    }

    private long GetCurrentUserId()
    {
        if (!AbpSession.UserId.HasValue)
            throw new UserFriendlyException("You must be signed in to continue.");
        return AbpSession.UserId.Value;
    }
}
