using Abp.Domain.Entities.Auditing;
using Shesha.Domain.Attributes;
using System;

namespace BoxFusion.SheshaPractice.Domain.Domain;

[Entity(TypeShortAlias = "Med.QueueEvent")]
public class QueueEvent : FullAuditedEntity<long>
{
    public virtual long QueueTicketId { get; set; }
    public virtual string EventType { get; set; }
    public virtual string OldStatus { get; set; }
    public virtual string NewStatus { get; set; }
    public virtual long? ChangedByClinicianUserId { get; set; }
    public virtual string Notes { get; set; }
    public virtual DateTime EventAt { get; set; }
}
