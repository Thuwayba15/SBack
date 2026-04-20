using Abp.Domain.Entities.Auditing;
using Shesha.Domain.Attributes;
using System;

namespace BoxFusion.SheshaPractice.Domain.Domain;

[Entity(TypeShortAlias = "Med.QueueTicket")]
public class QueueTicket : FullAuditedEntity<long>
{
    public virtual int FacilityId { get; set; }
    public virtual long VisitId { get; set; }
    public virtual long TriageAssessmentId { get; set; }
    public virtual DateTime QueueDate { get; set; }
    public virtual int QueueNumber { get; set; }
    public virtual string QueueStatus { get; set; }
    public virtual string CurrentStage { get; set; }
    public virtual bool IsActive { get; set; }
    public virtual DateTime EnteredQueueAt { get; set; }
    public virtual DateTime? CalledAt { get; set; }
    public virtual DateTime? ConsultationStartedAt { get; set; }
    public virtual long? ConsultationStartedByClinicianUserId { get; set; }
    public virtual DateTime? CompletedAt { get; set; }
    public virtual DateTime? CancelledAt { get; set; }
    public virtual string AssignedRoom { get; set; }
    public virtual long? CurrentClinicianUserId { get; set; }
    public virtual DateTime LastStatusChangedAt { get; set; }
}
