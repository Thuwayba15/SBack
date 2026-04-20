using Abp.Domain.Entities.Auditing;
using Shesha.Domain.Attributes;
using System;

namespace BoxFusion.SheshaPractice.Domain.Domain;

[Entity(TypeShortAlias = "Med.TriageAssessment")]
public class TriageAssessment : FullAuditedEntity<long>
{
    public virtual long VisitId { get; set; }
    public virtual string UrgencyLevel { get; set; }
    public virtual decimal PriorityScore { get; set; }
    public virtual string Explanation { get; set; }
    public virtual string RedFlagsDetected { get; set; }
    public virtual bool PositionPending { get; set; }
    public virtual string QueueMessage { get; set; }
    public virtual DateTime LastQueueUpdatedAt { get; set; }
    public virtual DateTime AssessedAt { get; set; }
}
