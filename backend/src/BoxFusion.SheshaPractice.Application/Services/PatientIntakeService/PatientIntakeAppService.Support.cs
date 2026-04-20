using Abp.UI;
using Abp.Timing;
using BoxFusion.SheshaPractice.Common.Services.PatientIntakeService.DTO;
using BoxFusion.SheshaPractice.Common.Services.PatientIntakeService.Pathways;
using BoxFusion.SheshaPractice.Common.Services.Shared;
using BoxFusion.SheshaPractice.Domain.Domain;
using BoxFusion.SheshaPractice.Domain.Enums;
using Newtonsoft.Json;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BoxFusion.SheshaPractice.Common.Services.PatientIntakeService;

public partial class PatientIntakeAppService
{
    private async Task<Visit> EnsureCurrentPatientVisitAsync(long visitId)
    {
        var visit = await _visitRepository.GetAsync(visitId);
        if (visit.PatientUserId != GetCurrentUserId())
            throw new UserFriendlyException("Visit does not belong to the current patient.");
        return visit;
    }

    private async Task<SymptomIntake> GetOrCreateIntakeAsync(long visitId)
    {
        var intake = (await _symptomRepository.GetAllListAsync(x => x.VisitId == visitId)).OrderByDescending(x => x.Id).FirstOrDefault();
        if (intake != null)
            return intake;
        intake = await _symptomRepository.InsertAsync(new SymptomIntake { VisitId = visitId, FreeTextComplaint = string.Empty, SubmittedAt = Clock.Now });
        await CurrentUnitOfWork.SaveChangesAsync();
        return intake;
    }

    private async Task SupersedeOtherActiveTicketsAsync(Visit visit)
    {
        var activeTickets = await _queueRepository.GetAllListAsync(x => x.IsActive);
        var visits = await _visitRepository.GetAllListAsync();
        foreach (var ticket in activeTickets.Where(x => x.VisitId != visit.Id))
        {
            var otherVisit = visits.FirstOrDefault(v => v.Id == ticket.VisitId);
            if (otherVisit?.PatientUserId != visit.PatientUserId)
                continue;

            var previousStatus = ticket.QueueStatus;
            ticket.IsActive = false;
            ticket.QueueStatus = MedPatientIntakeConstants.QueueStatusCancelled;
            ticket.CurrentStage = "Cancelled";
            ticket.CancelledAt = Clock.Now;
            ticket.LastStatusChangedAt = Clock.Now;
            otherVisit.Status = "Cancelled";
            await _queueRepository.UpdateAsync(ticket);
            await _visitRepository.UpdateAsync(otherVisit);
            await _queueEventRepository.InsertAsync(new QueueEvent
            {
                QueueTicketId = ticket.Id,
                EventType = MedPatientIntakeConstants.QueueEventStatusChanged,
                OldStatus = previousStatus,
                NewStatus = MedPatientIntakeConstants.QueueStatusCancelled,
                Notes = $"Queue ticket superseded by new visit {visit.Id}.",
                EventAt = Clock.Now
            });
        }
    }

    private async Task<QueueTicket> GetOrCreateActiveQueueTicketAsync(Visit visit, TriageAssessment triage, DateTime at)
    {
        var existing = (await _queueRepository.GetAllListAsync(x => x.VisitId == visit.Id && x.IsActive)).FirstOrDefault();
        if (existing != null)
            return existing;

        var facilityId = visit.FacilityId ?? (await _facilityRepository.GetAllListAsync(x => x.IsActive)).FirstOrDefault()?.Id;
        if (!facilityId.HasValue)
            throw new UserFriendlyException("No active facility is available for queue assignment.");

        var sameDayTickets = await _queueRepository.GetAllListAsync(x => x.FacilityId == facilityId.Value && x.QueueDate.Date == at.Date);
        var queue = await _queueRepository.InsertAsync(new QueueTicket
        {
            FacilityId = facilityId.Value,
            VisitId = visit.Id,
            TriageAssessmentId = triage.Id,
            QueueDate = at.Date,
            QueueNumber = sameDayTickets.Count + 1,
            QueueStatus = MedPatientIntakeConstants.QueueStatusWaiting,
            CurrentStage = "Waiting",
            IsActive = true,
            EnteredQueueAt = at,
            LastStatusChangedAt = at
        });
        await CurrentUnitOfWork.SaveChangesAsync();
        await _queueEventRepository.InsertAsync(new QueueEvent
        {
            QueueTicketId = queue.Id,
            EventType = MedPatientIntakeConstants.QueueEventEntered,
            NewStatus = queue.QueueStatus,
            EventAt = at,
            Notes = "Queue ticket created after triage completion."
        });
        return queue;
    }

    private static IntakeQuestionDto MapPathwayInputToQuestion(PathwayInputJson input)
    {
        return new IntakeQuestionDto
        {
            QuestionKey = input.Id,
            QuestionText = input.Label,
            InputType = MapInputType(input.Type),
            DisplayOrder = input.DisplayOrder ?? int.MaxValue,
            IsRequired = input.Required,
            ShowWhenExpression = input.ShowWhenExpression,
            AnswerOptions = input.Options.Select(option => new IntakeQuestionOptionDto { Value = option.Value, Label = option.Label }).ToList()
        };
    }

    private static string MapInputType(string type)
    {
        return type?.ToLowerInvariant() switch
        {
            "boolean" => "Boolean",
            "single_select" => "SingleSelect",
            "multiselect" => "MultiSelect",
            "multi_select" => "MultiSelect",
            "number" => "Number",
            _ => "Text"
        };
    }

    private static PathwayClassificationCandidateDto MapClassificationCandidate(PathwayClassificationCandidate candidate)
    {
        return new PathwayClassificationCandidateDto
        {
            PathwayId = candidate.PathwayId,
            TotalScore = candidate.TotalScore,
            ConfidenceBand = candidate.ConfidenceBand.ToString(),
            MatchedSignals = candidate.MatchedSignals.Select(x => new PathwayClassificationSignalDto { SignalType = x.SignalType, MatchedTerm = x.MatchedTerm, Weight = x.Weight }).ToList()
        };
    }

    private static List<PathwayRuleTraceDto> MapRuleTrace(IEnumerable<PathwayRuleTraceItem> ruleTrace)
    {
        return ruleTrace.Select(x => new PathwayRuleTraceDto { RuleId = x.RuleId, Label = x.Label, Triggered = x.Triggered, EffectsSummary = x.EffectsSummary }).ToList();
    }

    private static PathwayTriggeredLinkDto MapTriggeredLink(PathwayTriggeredLink link)
    {
        return new PathwayTriggeredLinkDto { Id = link.Id, Label = link.Label, TargetPathwayId = link.TargetPathwayId, SourcePage = link.SourcePage };
    }

    private static string SerializeStringList(IEnumerable<string> values)
    {
        return JsonConvert.SerializeObject((values ?? Array.Empty<string>()).Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToList());
    }

    private static List<string> DeserializeList(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return new List<string>();
        try { return JsonConvert.DeserializeObject<List<string>>(value) ?? new List<string>(); }
        catch { return new List<string>(); }
    }

    private static List<string> EvaluateGlobalUrgency(string freeText, IReadOnlyDictionary<string, object> answers)
    {
        var reasons = new List<string>();
        if (HasGlobalUrgentPositiveAnswers(answers))
            reasons.Add("global_urgent_check_positive");
        var text = (freeText ?? string.Empty).ToLowerInvariant();
        if (text.Contains("can't breathe") || text.Contains("cannot breathe") || text.Contains("struggling to breathe") || text.Contains("severe chest pain") || text.Contains("bleeding heavily") || text.Contains("passed out"))
            reasons.Add("urgent_keyword_detected");
        return reasons;
    }

    private static bool HasGlobalUrgentPositiveAnswers(IReadOnlyDictionary<string, object> answers)
    {
        return GetBooleanAnswer(answers, "urgentSevereBreathing") || GetBooleanAnswer(answers, "urgentSevereChestPain") ||
               GetBooleanAnswer(answers, "urgentUncontrolledBleeding") || GetBooleanAnswer(answers, "urgentCollapse") ||
               GetBooleanAnswer(answers, "urgentConfusion");
    }

    private static bool GetBooleanAnswer(IReadOnlyDictionary<string, object> answers, string key)
    {
        if (answers == null || !answers.TryGetValue(key, out var value) || value == null)
            return false;
        if (value is bool boolValue)
            return boolValue;
        var text = value.ToString()?.Trim();
        return string.Equals(text, "true", StringComparison.OrdinalIgnoreCase) || string.Equals(text, "yes", StringComparison.OrdinalIgnoreCase);
    }

    private static List<IntakeQuestionDto> BuildUrgentQuestions()
    {
        return new List<IntakeQuestionDto>
        {
            new() { QuestionKey = "urgentSevereBreathing", QuestionText = "Are you struggling to breathe right now?", InputType = "Boolean", DisplayOrder = 1, IsRequired = true },
            new() { QuestionKey = "urgentSevereChestPain", QuestionText = "Do you have severe chest pain right now?", InputType = "Boolean", DisplayOrder = 2, IsRequired = true },
            new() { QuestionKey = "urgentUncontrolledBleeding", QuestionText = "Do you have heavy bleeding that is not stopping?", InputType = "Boolean", DisplayOrder = 3, IsRequired = true },
            new() { QuestionKey = "urgentCollapse", QuestionText = "Did you faint, collapse, or lose consciousness today?", InputType = "Boolean", DisplayOrder = 4, IsRequired = true },
            new() { QuestionKey = "urgentConfusion", QuestionText = "Are you currently confused, unusually sleepy, or difficult to wake?", InputType = "Boolean", DisplayOrder = 5, IsRequired = true }
        };
    }

    private string BuildSubjectiveSummary(SymptomIntake intake, IReadOnlyDictionary<string, object> answers)
    {
        var parts = new List<string>();
        if (!string.IsNullOrWhiteSpace(intake.FreeTextComplaint))
            parts.Add($"Chief complaint: {intake.FreeTextComplaint.Trim()}");
        var symptoms = DeserializeList(intake.SelectedSymptoms)
            .Concat(DeserializeList(intake.ExtractedPrimarySymptoms))
            .Where(item => !string.IsNullOrWhiteSpace(item))
            .Select(item => item.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (symptoms.Count > 0)
            parts.Add($"Symptoms reported: {string.Join(", ", symptoms)}");

        if (answers == null || answers.Count == 0)
            return string.Join("\n", parts);

        var inputLookup = _definitionProvider.GetAllActive()
            .SelectMany(item => item.Inputs)
            .Where(item => string.Equals(item.Stage, "patient_intake", StringComparison.OrdinalIgnoreCase))
            .GroupBy(item => item.Id, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(item => item.Key, item => item.First().Label, StringComparer.OrdinalIgnoreCase);

        var keyDetails = answers
            .Where(item => ShouldIncludeAnswerInSummary(item.Value))
            .Select(item =>
            {
                var label = inputLookup.TryGetValue(item.Key, out var mappedLabel) ? mappedLabel : HumanizeAnswerKey(item.Key);
                return BuildReadableSummaryAnswer(label, item.Value);
            })
            .Where(item => !string.IsNullOrWhiteSpace(item))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (keyDetails.Count > 0)
            parts.Add($"Key details: {string.Join(" ", keyDetails)}");

        return string.Join("\n", parts);
    }

    private static string FormatAnswer(object value)
    {
        if (value is string stringValue)
            return stringValue.Trim();

        if (value is IEnumerable<object> objectList && value is not string)
        {
            return string.Join(", ", objectList
                .Select(FormatAnswerItem)
                .Where(item => !string.IsNullOrWhiteSpace(item) && !string.Equals(item, "none", StringComparison.OrdinalIgnoreCase)));
        }

        if (value is IEnumerable enumerable && value is not string)
        {
            var values = new List<string>();
            foreach (var item in enumerable)
            {
                var text = FormatAnswerItem(item);
                if (!string.IsNullOrWhiteSpace(text) && !string.Equals(text, "none", StringComparison.OrdinalIgnoreCase))
                    values.Add(text);
            }

            return string.Join(", ", values);
        }

        return Convert.ToString(value)?.Trim() ?? string.Empty;
    }

    private static bool ShouldIncludeAnswerInSummary(object value)
    {
        if (value == null)
            return false;

        if (value is bool booleanValue)
            return booleanValue;

        if (value is string stringValue)
        {
            return !string.IsNullOrWhiteSpace(stringValue) &&
                   !string.Equals(stringValue.Trim(), "false", StringComparison.OrdinalIgnoreCase) &&
                   !string.Equals(stringValue.Trim(), "no", StringComparison.OrdinalIgnoreCase);
        }

        if (value is IEnumerable enumerable && value is not string)
        {
            foreach (var item in enumerable)
            {
                var text = FormatAnswerItem(item);
                if (!string.IsNullOrWhiteSpace(text) && !string.Equals(text, "none", StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            return false;
        }

        return true;
    }

    private static string BuildReadableSummaryAnswer(string label, object value)
    {
        var safeLabel = label?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(safeLabel))
            return string.Empty;

        if (value is bool booleanValue)
            return booleanValue ? (safeLabel.EndsWith(".", StringComparison.Ordinal) ? safeLabel : $"{safeLabel}.") : string.Empty;

        var formattedValue = FormatAnswer(value);
        if (string.IsNullOrWhiteSpace(formattedValue))
            return string.Empty;

        return safeLabel switch
        {
            "Main concern" => $"Main concern: {formattedValue}.",
            "Danger signs reported" => $"Danger signs reported: {formattedValue}.",
            _ => $"{safeLabel}: {formattedValue}."
        };
    }

    private static string FormatAnswerItem(object value)
    {
        var text = Convert.ToString(value)?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(text))
            return string.Empty;

        return text switch
        {
            "fainting" => "Fainting/collapse",
            "severe-pain" => "Severe pain",
            "breathing" => "Difficulty breathing",
            "cannot-drink" => "Cannot keep fluids down",
            _ => text
        };
    }

    private static string HumanizeAnswerKey(string key)
    {
        if (string.IsNullOrWhiteSpace(key))
            return string.Empty;

        var normalizedKey = key.Trim();
        return normalizedKey.ToLowerInvariant() switch
        {
            "urgentseverebreathing" => "Severe difficulty breathing reported",
            "urgentseverechestpain" => "Severe chest pain reported",
            "urgentuncontrolledbleeding" => "Uncontrolled bleeding reported",
            "urgentcollapse" => "Collapse or blackout reported",
            "urgentconfusion" => "Confusion or reduced responsiveness reported",
            "hasfever" => "Fever reported",
            "haschestpain" => "Chest pain reported",
            "hasdifficultybreathing" => "Difficulty breathing reported",
            "iscoughingblood" => "Coughing up blood reported",
            "hassputum" => "Sputum/phlegm reported",
            "durationdays" => "Duration",
            "coughdurationweeks" => "Cough duration in weeks",
            "mainconcern" => "Main concern",
            "chiefconcern" => "Main concern",
            "dangersigns" => "Danger signs reported",
            "dizzinesstype" => "Type of dizziness",
            "symptomonset" => "Symptom onset",
            _ => HumanizeFreeFormKey(normalizedKey)
        };
    }

    private static string HumanizeFreeFormKey(string key)
    {
        if (string.IsNullOrWhiteSpace(key))
            return string.Empty;

        var builder = new StringBuilder();
        for (var index = 0; index < key.Length; index++)
        {
            var character = key[index];
            if (index > 0 && char.IsUpper(character) && key[index - 1] != ' ')
                builder.Append(' ');

            builder.Append(character == '_' ? ' ' : character);
        }

        var text = builder.ToString().Trim();
        if (string.IsNullOrWhiteSpace(text))
            return string.Empty;

        text = text
            .Replace("Please describe your main concern in one sentence.", "Main concern", StringComparison.OrdinalIgnoreCase)
            .Replace("Select any danger signs now.", "Danger signs reported", StringComparison.OrdinalIgnoreCase);

        return char.ToUpperInvariant(text[0]) + text[1..];
    }

    private static string BuildQueueStatus(QueueTicket queue, string urgency)
    {
        if (urgency == "Urgent")
            return $"Queue #{queue.QueueNumber}: urgent case flagged for immediate clinical attention.";
        if (urgency == "Priority")
            return $"Queue #{queue.QueueNumber}: marked as priority and currently waiting.";
        return $"Queue #{queue.QueueNumber}: checked in and waiting for clinician call.";
    }

    private long GetCurrentUserId()
    {
        if (!AbpSession.UserId.HasValue)
            throw new UserFriendlyException("You must be signed in to continue.");
        return AbpSession.UserId.Value;
    }
}
