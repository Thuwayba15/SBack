using Abp.Domain.Entities.Auditing;
using Shesha.Domain.Attributes;
using System;

namespace BoxFusion.SheshaPractice.Domain.Domain;

[Entity(TypeShortAlias = "Med.ConsultationTranscript")]
public class ConsultationTranscript : FullAuditedEntity<long>
{
    public virtual long EncounterNoteId { get; set; }
    public virtual long CapturedByClinicianUserId { get; set; }
    public virtual string InputMode { get; set; }
    public virtual string RawTranscriptText { get; set; }
    public virtual string TranslatedTranscriptText { get; set; }
    public virtual string LanguageDetected { get; set; }
    public virtual DateTime CapturedAt { get; set; }
}
