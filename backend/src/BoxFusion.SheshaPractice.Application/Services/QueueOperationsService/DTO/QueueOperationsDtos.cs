using Abp.Application.Services.Dto;
using System;
using System.Collections.Generic;

namespace BoxFusion.SheshaPractice.Common.Services.QueueOperationsService.DTO;

public class GetClinicianQueueInput : PagedAndSortedResultRequestDto
{
    public int? FacilityId { get; set; }
    public string SearchText { get; set; }
    public List<string> QueueStatuses { get; set; } = new();
    public List<string> UrgencyLevels { get; set; } = new();
}

public class ClinicianQueueDashboardDto
{
    public int TotalCount { get; set; }
    public List<ClinicianQueueItemDto> Items { get; set; } = new();
    public ClinicianQueueSummaryDto Summary { get; set; }
}

public class ClinicianQueueItemDto
{
    public long QueueTicketId { get; set; }
    public long VisitId { get; set; }
    public long PatientUserId { get; set; }
    public string PatientName { get; set; }
    public int QueueNumber { get; set; }
    public string QueueStatus { get; set; }
    public string CurrentStage { get; set; }
    public string UrgencyLevel { get; set; }
    public decimal PriorityScore { get; set; }
    public DateTime EnteredQueueAt { get; set; }
    public int WaitingMinutes { get; set; }
    public bool IsActive { get; set; }
}

public class ClinicianQueueSummaryDto
{
    public int WaitingCount { get; set; }
    public int AverageWaitingMinutes { get; set; }
    public int UrgentCount { get; set; }
    public int SeenTodayCount { get; set; }
    public int CalledCount { get; set; }
    public int InConsultationCount { get; set; }
}

public class GetQueueTicketForReviewInput
{
    public long Id { get; set; }
    public int? FacilityId { get; set; }
}

public class ClinicianQueueReviewDto
{
    public long QueueTicketId { get; set; }
    public long VisitId { get; set; }
    public long PatientUserId { get; set; }
    public string PatientName { get; set; }
    public int QueueNumber { get; set; }
    public string QueueStatus { get; set; }
    public string CurrentStage { get; set; }
    public DateTime EnteredQueueAt { get; set; }
    public int WaitingMinutes { get; set; }
    public string UrgencyLevel { get; set; }
    public decimal PriorityScore { get; set; }
    public string TriageExplanation { get; set; }
    public List<string> RedFlags { get; set; } = new();
    public List<string> Reasoning { get; set; } = new();
    public string ChiefComplaint { get; set; }
    public List<string> SelectedSymptoms { get; set; } = new();
    public List<string> ExtractedPrimarySymptoms { get; set; } = new();
    public string SubjectiveSummary { get; set; }
    public string ClinicianSummary { get; set; }
    public string ConsultationPath { get; set; }
    public string PatientHistoryPath { get; set; }
}

public class UpdateQueueTicketStatusInput
{
    public long QueueTicketId { get; set; }
    public int? FacilityId { get; set; }
    public string NewStatus { get; set; }
    public string Note { get; set; }
}

public class UpdateQueueTicketStatusOutput
{
    public long QueueTicketId { get; set; }
    public string OldStatus { get; set; }
    public string NewStatus { get; set; }
    public string CurrentStage { get; set; }
    public DateTime ChangedAt { get; set; }
    public long VisitId { get; set; }
    public long PatientUserId { get; set; }
}

public class OverrideQueueTicketUrgencyInput
{
    public long QueueTicketId { get; set; }
    public int? FacilityId { get; set; }
    public string UrgencyLevel { get; set; }
    public string Note { get; set; }
}

public class OverrideQueueTicketUrgencyOutput
{
    public long QueueTicketId { get; set; }
    public long VisitId { get; set; }
    public long PatientUserId { get; set; }
    public string PreviousUrgencyLevel { get; set; }
    public string UrgencyLevel { get; set; }
    public decimal PriorityScore { get; set; }
}
