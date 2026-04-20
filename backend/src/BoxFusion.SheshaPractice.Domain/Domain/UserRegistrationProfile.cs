using Abp.Domain.Entities.Auditing;
using Shesha.Domain.Attributes;
using System;

namespace BoxFusion.SheshaPractice.Domain.Domain;

[Entity(TypeShortAlias = "Med.UserRegistrationProfile")]
public class UserRegistrationProfile : FullAuditedEntity<long>
{
    public virtual long UserId { get; set; }
    public virtual string AccountType { get; set; }
    public virtual string RequestedRegistrationRole { get; set; }
    public virtual bool IsClinicianApprovalPending { get; set; }
    public virtual string ApprovalStatus { get; set; }
    public virtual string ApprovalDecisionReason { get; set; }
    public virtual string ProfessionType { get; set; }
    public virtual string RegulatoryBody { get; set; }
    public virtual string RegistrationNumber { get; set; }
    public virtual string IdNumber { get; set; }
    public virtual DateTime? DateOfBirth { get; set; }
    public virtual int? RequestedFacilityId { get; set; }
    public virtual string RequestedFacilityName { get; set; }
    public virtual int? ClinicianFacilityId { get; set; }
    public virtual DateTime? ClinicianSubmittedAt { get; set; }
    public virtual DateTime? ClinicianApprovedAt { get; set; }
    public virtual long? ClinicianApprovedByUserId { get; set; }
    public virtual DateTime? ClinicianDeclinedAt { get; set; }
    public virtual long? ClinicianDeclinedByUserId { get; set; }
}
