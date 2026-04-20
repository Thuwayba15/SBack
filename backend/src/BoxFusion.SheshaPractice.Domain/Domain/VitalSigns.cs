using Abp.Domain.Entities.Auditing;
using Shesha.Domain.Attributes;
using System;

namespace BoxFusion.SheshaPractice.Domain.Domain;

[Entity(TypeShortAlias = "Med.VitalSigns")]
public class VitalSigns : FullAuditedEntity<long>
{
    public virtual long VisitId { get; set; }
    public virtual long RecordedByClinicianUserId { get; set; }
    public virtual string Phase { get; set; }
    public virtual bool IsLatest { get; set; }
    public virtual int? BloodPressureSystolic { get; set; }
    public virtual int? BloodPressureDiastolic { get; set; }
    public virtual int? HeartRate { get; set; }
    public virtual int? RespiratoryRate { get; set; }
    public virtual decimal? TemperatureCelsius { get; set; }
    public virtual int? OxygenSaturation { get; set; }
    public virtual decimal? BloodGlucose { get; set; }
    public virtual decimal? WeightKg { get; set; }
    public virtual DateTime RecordedAt { get; set; }
}
