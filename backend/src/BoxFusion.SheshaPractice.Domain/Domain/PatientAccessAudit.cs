using Abp.Domain.Entities.Auditing;
using Shesha.Domain.Attributes;
using System;

namespace BoxFusion.SheshaPractice.Domain.Domain;

[Entity(TypeShortAlias = "Med.PatientAccessAudit")]
public class PatientAccessAudit : FullAuditedEntity<long>
{
    public virtual long PatientUserId { get; set; }
    public virtual long ClinicianUserId { get; set; }
    public virtual long? VisitId { get; set; }
    public virtual int? FacilityId { get; set; }
    public virtual string AccessType { get; set; }
    public virtual string AccessReason { get; set; }
    public virtual string Notes { get; set; }
    public virtual DateTime AccessedAt { get; set; }
}
