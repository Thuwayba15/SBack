using Abp.Domain.Entities.Auditing;
using Shesha.Domain.Attributes;
using System;

namespace BoxFusion.SheshaPractice.Domain.Domain;

[Entity(TypeShortAlias = "Med.SymptomIntake")]
public class SymptomIntake : FullAuditedEntity<long>
{
    public virtual long VisitId { get; set; }
    public virtual string FreeTextComplaint { get; set; }
    public virtual string SelectedSymptoms { get; set; }
    public virtual string ExtractedPrimarySymptoms { get; set; }
    public virtual string ExtractionSource { get; set; }
    public virtual string MappedInputValues { get; set; }
    public virtual string FollowUpAnswersJson { get; set; }
    public virtual string SubjectiveSummary { get; set; }
    public virtual DateTime SubmittedAt { get; set; }
}
