using Abp.Domain.Entities.Auditing;
using Shesha.Domain.Attributes;
using System;

namespace BoxFusion.SheshaPractice.Domain.Domain;

[Entity(TypeShortAlias = "Med.ClinicianFacilityAssignment")]
public class ClinicianFacilityAssignment : FullAuditedEntity<long>
{
    public virtual long ClinicianUserId { get; set; }
    public virtual int FacilityId { get; set; }
    public virtual bool IsActive { get; set; } = true;
    public virtual DateTime AssignedAt { get; set; }
    public virtual string Notes { get; set; }
}
