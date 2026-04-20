using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace BoxFusion.SheshaPractice.Common.Services.PatientIntakeService.DTO;

public class PatientCheckInInput
{
    public int SelectedFacilityId { get; set; }
}

public class PatientCheckInOutput
{
    public long VisitId { get; set; }
    public int FacilityId { get; set; }
    public string FacilityName { get; set; }
    public DateTime StartedAt { get; set; }
    public string PathwayKey { get; set; }
}

public class CaptureSymptomsInput
{
    [Required]
    public long VisitId { get; set; }

    [StringLength(4000)]
    public string FreeText { get; set; }

    public List<string> SelectedSymptoms { get; set; } = new();
}

public class CaptureSymptomsOutput
{
    public DateTime CapturedAt { get; set; }
}

public class ExtractSymptomsInput : CaptureSymptomsInput
{
}

public class ExtractSymptomsOutput
{
    public List<string> ExtractedPrimarySymptoms { get; set; } = new();
    public string ExtractionSource { get; set; }
    public List<string> LikelyPathwayIds { get; set; } = new();
    public List<PathwayClassificationCandidateDto> Candidates { get; set; } = new();
    public string SelectedPathwayKey { get; set; }
    public string IntakeMode { get; set; }
    public string ConfidenceBand { get; set; }
    public bool ShouldAskDisambiguation { get; set; }
    public string DisambiguationPrompt { get; set; }
    public List<string> FallbackSectionIds { get; set; } = new();
    public List<string> FallbackSummaryIds { get; set; } = new();
    public Dictionary<string, object> MappedInputValues { get; set; } = new();
    public List<FollowUpPlanDto> FollowUpPlans { get; set; } = new();
}

public class PathwayClassificationCandidateDto
{
    public string PathwayId { get; set; }
    public decimal TotalScore { get; set; }
    public string ConfidenceBand { get; set; }
    public List<PathwayClassificationSignalDto> MatchedSignals { get; set; } = new();
}

public class PathwayClassificationSignalDto
{
    public string SignalType { get; set; }
    public string MatchedTerm { get; set; }
    public decimal Weight { get; set; }
}

public class FollowUpPlanDto
{
    public string PlanKey { get; set; }
    public string Title { get; set; }
    public string PathwayKey { get; set; }
    public string PrimarySymptom { get; set; }
    public string IntakeMode { get; set; }
    public List<string> FallbackSummaryIds { get; set; } = new();
}

public class GetIntakeQuestionsInput
{
    public long? VisitId { get; set; }

    [Required]
    [StringLength(128)]
    public string PathwayKey { get; set; }

    [StringLength(128)]
    public string PrimarySymptom { get; set; }

    [StringLength(4000)]
    public string FreeText { get; set; }

    public List<string> SelectedSymptoms { get; set; } = new();
    public List<string> ExtractedPrimarySymptoms { get; set; } = new();
    public List<string> FallbackSummaryIds { get; set; } = new();
    public bool UseApcFallback { get; set; }

    [StringLength(64)]
    public string StageId { get; set; }

    [StringLength(32)]
    public string Audience { get; set; }

    public Dictionary<string, object> Answers { get; set; } = new();
    public Dictionary<string, object> Observations { get; set; } = new();
}

public class GetIntakeQuestionsOutput
{
    public List<IntakeQuestionDto> QuestionSet { get; set; } = new();
    public List<PathwayRuleTraceDto> RuleTrace { get; set; } = new();
}

public class IntakeQuestionDto
{
    public string QuestionKey { get; set; }
    public string QuestionText { get; set; }
    public string InputType { get; set; }
    public int DisplayOrder { get; set; }
    public bool IsRequired { get; set; }
    public List<IntakeQuestionOptionDto> AnswerOptions { get; set; } = new();
    public string ShowWhenExpression { get; set; }
}

public class IntakeQuestionOptionDto
{
    public string Value { get; set; }
    public string Label { get; set; }
}

public class UrgentCheckInput
{
    [Required]
    public long VisitId { get; set; }

    [StringLength(128)]
    public string PathwayKey { get; set; }

    [StringLength(32)]
    public string IntakeMode { get; set; }

    [StringLength(4000)]
    public string FreeText { get; set; }

    public List<string> SelectedSymptoms { get; set; } = new();
    public List<string> ExtractedPrimarySymptoms { get; set; } = new();
    public List<string> FallbackSummaryIds { get; set; } = new();
    public Dictionary<string, object> Answers { get; set; } = new();
}

public class UrgentCheckOutput
{
    public List<IntakeQuestionDto> QuestionSet { get; set; } = new();
    public bool IsUrgent { get; set; }
    public bool ShouldFastTrack { get; set; }
    public List<string> TriggerReasons { get; set; } = new();
    public string IntakeMode { get; set; }
    public List<string> FallbackSummaryIds { get; set; } = new();
    public string Message { get; set; }
}

public class AssessTriageInput
{
    [Required]
    public long VisitId { get; set; }

    [StringLength(4000)]
    public string FreeText { get; set; }

    public List<string> SelectedSymptoms { get; set; } = new();
    public List<string> ExtractedPrimarySymptoms { get; set; } = new();
    public Dictionary<string, object> Answers { get; set; } = new();
    public Dictionary<string, object> Observations { get; set; } = new();
    public List<AssessTriageFollowUpPlanInput> FollowUpPlans { get; set; } = new();
    public List<AssessTriageFollowUpQuestionInput> FollowUpQuestions { get; set; } = new();
}

public class AssessTriageFollowUpPlanInput
{
    public string PathwayKey { get; set; }
    public string PrimarySymptom { get; set; }
    public string IntakeMode { get; set; }
    public List<string> FallbackSummaryIds { get; set; } = new();
}

public class AssessTriageFollowUpQuestionInput
{
    public string PlanKey { get; set; }
    public string PathwayKey { get; set; }
    public string IntakeMode { get; set; }
    public string QuestionKey { get; set; }
    public string QuestionText { get; set; }
    public string InputType { get; set; }
}

public class AssessTriageOutput
{
    public TriageResultDto Triage { get; set; }
    public QueueStatusDto Queue { get; set; }
    public PathwayExecutionSummaryDto Execution { get; set; } = new();
}

public class TriageResultDto
{
    public string UrgencyLevel { get; set; }
    public string Explanation { get; set; }
    public List<string> RedFlags { get; set; } = new();
}

public class QueueStatusDto
{
    public long QueueTicketId { get; set; }
    public int QueueNumber { get; set; }
    public string QueueStatus { get; set; }
    public string CurrentStage { get; set; }
    public bool PositionPending { get; set; }
    public string Message { get; set; }
    public DateTime LastUpdatedAt { get; set; }
    public DateTime EnteredQueueAt { get; set; }
}

public class PathwayRuleTraceDto
{
    public string RuleId { get; set; }
    public string Label { get; set; }
    public bool Triggered { get; set; }
    public string EffectsSummary { get; set; }
}

public class PathwayTriggeredLinkDto
{
    public string Id { get; set; }
    public string Label { get; set; }
    public string TargetPathwayId { get; set; }
    public int? SourcePage { get; set; }
}

public class PathwayExecutionSummaryDto
{
    public List<string> TriggeredRedFlags { get; set; } = new();
    public Dictionary<string, string> TriageIndicators { get; set; } = new();
    public List<string> TriggeredOutcomeIds { get; set; } = new();
    public List<string> TriggeredRecommendationIds { get; set; } = new();
    public List<PathwayTriggeredLinkDto> TriggeredLinks { get; set; } = new();
    public List<PathwayRuleTraceDto> RuleTrace { get; set; } = new();
}

public class GetCurrentQueueStatusInput
{
    public long VisitId { get; set; }
}
