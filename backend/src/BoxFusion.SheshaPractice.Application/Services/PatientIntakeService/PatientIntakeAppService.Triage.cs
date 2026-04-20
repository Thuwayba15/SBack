using Abp.UI;
using Abp.Timing;
using BoxFusion.SheshaPractice.Common.Services.PatientIntakeService.DTO;
using BoxFusion.SheshaPractice.Common.Services.PatientIntakeService.Pathways;
using BoxFusion.SheshaPractice.Common.Services.Shared;
using BoxFusion.SheshaPractice.Domain.Domain;
using BoxFusion.SheshaPractice.Domain.Enums;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace BoxFusion.SheshaPractice.Common.Services.PatientIntakeService;

public partial class PatientIntakeAppService
{
    public async Task<UrgentCheckOutput> UrgentCheck(UrgentCheckInput input)
    {
        Visit visit = null;
        if (input.VisitId > 0)
            visit = await EnsureCurrentPatientVisitAsync(input.VisitId);

        var pathwayKey = string.IsNullOrWhiteSpace(input.PathwayKey) ? visit?.PathwayKey : input.PathwayKey.Trim();
        if (string.IsNullOrWhiteSpace(pathwayKey) || pathwayKey == MedPatientIntakeConstants.UnassignedPathwayKey)
            pathwayKey = MedPatientIntakeConstants.GeneralFallbackPathwayKey;

        var execution = _pathwayExecutionEngine.Execute(new PathwayExecutionRequest
        {
            PathwayId = pathwayKey,
            StageId = "urgent_check",
            Audience = "patient",
            PrimarySymptoms = input.ExtractedPrimarySymptoms ?? new List<string>(),
            Answers = input.Answers ?? new Dictionary<string, object>(),
            Observations = new Dictionary<string, object>()
        });

        var reasons = EvaluateGlobalUrgency(input.FreeText, input.Answers ?? new Dictionary<string, object>())
            .Concat(execution.TriggeredRedFlags)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        var isUrgent = reasons.Count > 0 || string.Equals(execution.TriageIndicators.GetValueOrDefault("urgencyLevel"), "Urgent", StringComparison.OrdinalIgnoreCase);

        return new UrgentCheckOutput
        {
            QuestionSet = BuildUrgentQuestions(),
            IsUrgent = isUrgent,
            ShouldFastTrack = isUrgent,
            TriggerReasons = reasons,
            IntakeMode = string.IsNullOrWhiteSpace(input.IntakeMode) ? MedPatientIntakeConstants.IntakeModeApprovedJson : input.IntakeMode,
            FallbackSummaryIds = input.FallbackSummaryIds ?? new List<string>(),
            Message = isUrgent ? "Urgent signs detected. We are fast-tracking your intake." : "Urgent check completed. Continue to symptom intake."
        };
    }

    public async Task<AssessTriageOutput> AssessTriage(AssessTriageInput input)
    {
        var visit = await EnsureCurrentPatientVisitAsync(input.VisitId);
        var intake = await GetOrCreateIntakeAsync(visit.Id);
        var pathwayKey = string.IsNullOrWhiteSpace(visit.PathwayKey) || visit.PathwayKey == MedPatientIntakeConstants.UnassignedPathwayKey
            ? MedPatientIntakeConstants.GeneralFallbackPathwayKey
            : visit.PathwayKey;
        var answers = input.Answers ?? new Dictionary<string, object>();
        var mergedTriage = ResolveMergedTriageAssessment(input, pathwayKey, answers, input.Observations ?? new Dictionary<string, object>());
        var execution = mergedTriage.Execution;
        var urgency = mergedTriage.UrgencyLevel;
        var explanation = mergedTriage.Explanation;
        var score = mergedTriage.PriorityScore;
        if (HasGlobalUrgentPositiveAnswers(answers))
        {
            urgency = "Urgent";
            explanation = "Urgent triage because one or more emergency safety checks were positive.";
            score = Math.Max(score, 95m);
            if (!execution.TriggeredRedFlags.Contains("global_urgent_check_positive", StringComparer.OrdinalIgnoreCase))
                execution.TriggeredRedFlags.Add("global_urgent_check_positive");
        }

        var assessedAt = Clock.Now;
        intake.FreeTextComplaint ??= input.FreeText?.Trim();
        intake.SelectedSymptoms = SerializeStringList(input.SelectedSymptoms);
        intake.ExtractedPrimarySymptoms = SerializeStringList(input.ExtractedPrimarySymptoms);
        intake.FollowUpAnswersJson = JsonConvert.SerializeObject(answers);
        intake.SubjectiveSummary = BuildSubjectiveSummary(intake, answers);
        intake.SubmittedAt = assessedAt;
        await _symptomRepository.UpdateAsync(intake);

        var triage = await _triageRepository.InsertAsync(new TriageAssessment
        {
            VisitId = visit.Id,
            UrgencyLevel = urgency,
            PriorityScore = score,
            Explanation = explanation,
            RedFlagsDetected = SerializeStringList(execution.TriggeredRedFlags),
            PositionPending = false,
            QueueMessage = string.Empty,
            LastQueueUpdatedAt = assessedAt,
            AssessedAt = assessedAt
        });
        await CurrentUnitOfWork.SaveChangesAsync();

        await SupersedeOtherActiveTicketsAsync(visit);
        var queue = await GetOrCreateActiveQueueTicketAsync(visit, triage, assessedAt);
        triage.QueueMessage = BuildQueueStatus(queue, triage.UrgencyLevel);
        triage.LastQueueUpdatedAt = queue.LastStatusChangedAt;
        await _triageRepository.UpdateAsync(triage);
        visit.Status = MedPatientIntakeConstants.VisitStatusQueued;
        await _visitRepository.UpdateAsync(visit);
        await CurrentUnitOfWork.SaveChangesAsync();

        return BuildTriageOutput(triage, queue, execution);
    }

    public async Task<AssessTriageOutput> GetCurrentQueueStatus(GetCurrentQueueStatusInput input)
    {
        var visit = await EnsureCurrentPatientVisitAsync(input.VisitId);
        var triage = (await _triageRepository.GetAllListAsync(x => x.VisitId == visit.Id)).OrderByDescending(x => x.Id).FirstOrDefault();
        var queue = (await _queueRepository.GetAllListAsync(x => x.VisitId == visit.Id)).OrderByDescending(x => x.LastStatusChangedAt).FirstOrDefault();
        if (triage == null || queue == null)
            throw new UserFriendlyException("Queue status was not found for this visit.");
        return BuildTriageOutput(triage, queue);
    }

    private static AssessTriageOutput BuildTriageOutput(TriageAssessment triage, QueueTicket queue, PathwayExecutionResult execution = null)
    {
        return new AssessTriageOutput
        {
            Triage = new TriageResultDto
            {
                UrgencyLevel = triage.UrgencyLevel,
                Explanation = triage.Explanation,
                RedFlags = DeserializeList(triage.RedFlagsDetected)
            },
            Queue = new QueueStatusDto
            {
                QueueTicketId = queue.Id,
                QueueNumber = queue.QueueNumber,
                QueueStatus = queue.QueueStatus,
                CurrentStage = queue.CurrentStage,
                PositionPending = triage.PositionPending,
                Message = BuildQueueStatus(queue, triage.UrgencyLevel),
                LastUpdatedAt = queue.LastStatusChangedAt,
                EnteredQueueAt = queue.EnteredQueueAt
            },
            Execution = new PathwayExecutionSummaryDto
            {
                TriggeredRedFlags = execution?.TriggeredRedFlags ?? DeserializeList(triage.RedFlagsDetected),
                TriageIndicators = execution?.TriageIndicators ?? new Dictionary<string, string> { ["urgencyLevel"] = triage.UrgencyLevel, ["explanation"] = triage.Explanation },
                TriggeredOutcomeIds = execution?.TriggeredOutcomeIds ?? new List<string>(),
                TriggeredRecommendationIds = execution?.TriggeredRecommendationIds ?? new List<string>(),
                TriggeredLinks = execution?.TriggeredLinks.Select(MapTriggeredLink).ToList() ?? new List<PathwayTriggeredLinkDto>(),
                RuleTrace = execution == null ? new List<PathwayRuleTraceDto>() : MapRuleTrace(execution.RuleTrace)
            }
        };
    }
}
