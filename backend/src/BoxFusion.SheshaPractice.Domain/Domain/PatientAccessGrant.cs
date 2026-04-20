using Abp.Domain.Entities.Auditing;
using Shesha.Domain.Attributes;
using System;

namespace BoxFusion.SheshaPractice.Domain.Domain;

[Entity(TypeShortAlias = "Med.PatientAccessGrant")]
public class PatientAccessGrant : FullAuditedEntity<long>
{
    public virtual long PatientUserId { get; set; }
    public virtual long ClinicianUserId { get; set; }
    public virtual long? VisitId { get; set; }
    public virtual int? FacilityId { get; set; }
    public virtual bool IsActive { get; set; }
    public virtual DateTime GrantedAt { get; set; }
    public virtual DateTime? ExpiresAt { get; set; }
    public virtual string Reason { get; set; }
}
