using Abp.Domain.Entities.Auditing;
using Shesha.Domain.Attributes;
using System;

namespace BoxFusion.SheshaPractice.Domain.Domain;

[Entity(TypeShortAlias = "Med.EncounterNote")]
public class EncounterNote : FullAuditedEntity<long>
{
    public const int MaxTimelineSummaryLength = 2000;

    public virtual long VisitId { get; set; }
    public virtual long CreatedByClinicianUserId { get; set; }
    public virtual string IntakeSubjective { get; set; }
    public virtual string Subjective { get; set; }
    public virtual string Objective { get; set; }
    public virtual string Assessment { get; set; }
    public virtual string Plan { get; set; }
    public virtual string ClinicianTimelineSummary { get; set; }
    public virtual string PatientTimelineSummary { get; set; }
    public virtual string Status { get; set; }
    public virtual DateTime? FinalizedAt { get; set; }
}
