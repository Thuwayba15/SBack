using Abp.Domain.Entities.Auditing;
using Shesha.Domain.Attributes;
using System;

namespace BoxFusion.SheshaPractice.Domain.Domain;

[Entity(TypeShortAlias = "Med.Visit")]
public class Visit : FullAuditedEntity<long>
{
    public virtual long PatientUserId { get; set; }
    public virtual int? FacilityId { get; set; }
    public virtual long? AssignedClinicianUserId { get; set; }
    public virtual DateTime VisitDate { get; set; }
    public virtual string Status { get; set; }
    public virtual string PathwayKey { get; set; }
}
