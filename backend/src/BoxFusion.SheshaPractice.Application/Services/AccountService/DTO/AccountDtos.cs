using Abp.Application.Services.Dto;
using System;
using System.Collections.Generic;

namespace BoxFusion.SheshaPractice.Common.Services.AccountService.DTO;

public class RegisterInput
{
    public string FirstName { get; set; }
    public string LastName { get; set; }
    public string EmailAddress { get; set; }
    public string PhoneNumber { get; set; }
    public string Password { get; set; }
    public string ConfirmPassword { get; set; }
    public string IdNumber { get; set; }
    public DateTime? DateOfBirth { get; set; }
    public string AccountType { get; set; }
    public string ProfessionType { get; set; }
    public string RegulatoryBody { get; set; }
    public string RegistrationNumber { get; set; }
    public string RequestedFacility { get; set; }
    public int? RequestedFacilityId { get; set; }
}

public class RegisterOutput
{
    public bool CanLogin { get; set; }
    public string RegistrationRole { get; set; }
    public bool IsClinicianApprovalPending { get; set; }
    public string AuthState { get; set; }
    public long UserId { get; set; }
}

public class RegistrationFacilityDto : EntityDto<int>
{
    public string Name { get; set; }
}

public class RegistrationProfileDto : EntityDto<long>
{
    public long UserId { get; set; }
    public string UserName { get; set; }
    public string FullName { get; set; }
    public string EmailAddress { get; set; }
    public string PhoneNumber { get; set; }
    public string AccountType { get; set; }
    public string RequestedRegistrationRole { get; set; }
    public bool IsClinicianApprovalPending { get; set; }
    public string ApprovalStatus { get; set; }
    public string ApprovalDecisionReason { get; set; }
    public string ProfessionType { get; set; }
    public string RegulatoryBody { get; set; }
    public string RegistrationNumber { get; set; }
    public string IdNumber { get; set; }
    public DateTime? DateOfBirth { get; set; }
    public int? RequestedFacilityId { get; set; }
    public string RequestedFacilityName { get; set; }
    public int? ClinicianFacilityId { get; set; }
    public DateTime? ClinicianSubmittedAt { get; set; }
    public DateTime? ClinicianApprovedAt { get; set; }
    public DateTime? ClinicianDeclinedAt { get; set; }
    public string[] RoleNames { get; set; } = Array.Empty<string>();
}

public class GetUserRegistrationsInput : PagedAndSortedResultRequestDto
{
    public string Keyword { get; set; }
    public string AccountType { get; set; }
    public string ApprovalStatus { get; set; }
}

public class ApproveClinicianInput : EntityDto<long>
{
    public int? FacilityId { get; set; }
    public string DecisionReason { get; set; }
}

public class RejectClinicianInput : EntityDto<long>
{
    public string DecisionReason { get; set; }
}

public class CurrentLoginInformationsOutput
{
    public ApplicationInfoDto Application { get; set; }
    public CurrentLoginUserDto User { get; set; }
}

public class ApplicationInfoDto
{
    public string Version { get; set; }
    public Dictionary<string, bool> Features { get; set; } = new();
}

public class CurrentLoginUserDto
{
    public long Id { get; set; }
    public string UserName { get; set; }
    public string Name { get; set; }
    public string Surname { get; set; }
    public string EmailAddress { get; set; }
    public string PhoneNumber { get; set; }
    public string[] RoleNames { get; set; } = Array.Empty<string>();
    public string AccountType { get; set; }
    public string ApprovalStatus { get; set; }
    public bool IsClinicianApprovalPending { get; set; }
    public string AuthState { get; set; }
    public int? ClinicianFacilityId { get; set; }
}
