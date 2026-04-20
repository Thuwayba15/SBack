using System;
using System.Collections.Generic;

namespace BoxFusion.SheshaPractice.Common.Services.PatientTimelineService.DTO;

public class GetPatientTimelineInput
{
    public long PatientUserId { get; set; }
}

public class PatientTimelineDto
{
    public bool IsClinicianView { get; set; }
    public PatientTimelinePatientDto Patient { get; set; }
    public List<PatientTimelineVisitDto> Visits { get; set; } = new();
    public List<PatientTimelineEventDto> Timeline { get; set; } = new();
}

public class PatientTimelinePatientDto
{
    public long PatientUserId { get; set; }
    public string PatientName { get; set; }
    public string IdNumber { get; set; }
}

public class PatientTimelineVisitDto
{
    public long VisitId { get; set; }
    public DateTime VisitDate { get; set; }
    public string FacilityName { get; set; }
    public string Summary { get; set; }
    public string SummarySource { get; set; }
    public string UrgencyLevel { get; set; }
    public string QueueStatus { get; set; }
}

public class PatientTimelineEventDto
{
    public string EventType { get; set; }
    public DateTime EventAt { get; set; }
    public string Title { get; set; }
    public string Description { get; set; }
}
