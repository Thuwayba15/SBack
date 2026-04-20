using Abp.Domain.Entities.Auditing;
using Shesha.Domain.Attributes;

namespace BoxFusion.SheshaPractice.Domain.Domain;

[Entity(TypeShortAlias = "Med.MedFacility")]
public class MedFacility : FullAuditedEntity<int>
{
    public virtual string Name { get; set; }
    public virtual string Code { get; set; }
    public virtual string FacilityType { get; set; }
    public virtual string Province { get; set; }
    public virtual string District { get; set; }
    public virtual string Address { get; set; }
    public virtual bool IsActive { get; set; } = true;
}
