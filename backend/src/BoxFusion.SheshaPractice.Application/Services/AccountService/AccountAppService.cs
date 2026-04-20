using Abp.Authorization;
using Abp.Authorization.Users;
using Abp.Domain.Repositories;
using Abp.IdentityFramework;
using Abp.UI;
using BoxFusion.SheshaPractice.Common.Services.AccountService.DTO;
using BoxFusion.SheshaPractice.Domain.Domain;
using BoxFusion.SheshaPractice.Domain.Enums;
using Shesha;
using Shesha.Authorization.Roles;
using Shesha.Authorization.Users;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace BoxFusion.SheshaPractice.Common.Services.AccountService;

public class AccountAppService : SheshaAppServiceBase, IAccountAppService
{
    private const int DefaultTenantId = 1;

    private readonly UserManager _userManager;
    private readonly RoleManager _roleManager;
    private readonly IRepository<User, long> _userRepository;
    private readonly IRepository<Role, int> _roleRepository;
    private readonly IRepository<UserRegistrationProfile, long> _profileRepository;
    private readonly IRepository<MedFacility, int> _facilityRepository;

    public AccountAppService(
        UserManager userManager,
        RoleManager roleManager,
        IRepository<User, long> userRepository,
        IRepository<Role, int> roleRepository,
        IRepository<UserRegistrationProfile, long> profileRepository,
        IRepository<MedFacility, int> facilityRepository)
    {
        _userManager = userManager;
        _roleManager = roleManager;
        _userRepository = userRepository;
        _roleRepository = roleRepository;
        _profileRepository = profileRepository;
        _facilityRepository = facilityRepository;
    }

    [AbpAllowAnonymous]
    public async Task<RegisterOutput> Register(RegisterInput input)
    {
        ValidateRegistrationInput(input);

        var normalizedAccountType = NormalizeAccountType(input.AccountType);
        var isClinicianApplicant = string.Equals(normalizedAccountType, MedUserRegistrationConstants.AccountTypeClinician, StringComparison.Ordinal);
        var normalizedEmail = input.EmailAddress.Trim();
        var trimmedIdNumber = input.IdNumber?.Trim();
        var trimmedRegistrationNumber = input.RegistrationNumber?.Trim();

        await ValidateUniqueRegistrationFieldsAsync(normalizedEmail, trimmedIdNumber, trimmedRegistrationNumber, isClinicianApplicant);
        var facility = await ResolveRequestedFacilityAsync(input, isClinicianApplicant);
        await EnsureRoleExistsAsync(MedStaticRoleNames.Tenants.Patient);
        await EnsureRoleExistsAsync(MedStaticRoleNames.Tenants.Clinician);

        var user = new User
        {
            TenantId = DefaultTenantId,
            Name = input.FirstName.Trim(),
            Surname = input.LastName.Trim(),
            UserName = normalizedEmail,
            EmailAddress = normalizedEmail,
            PhoneNumber = input.PhoneNumber?.Trim(),
            IsActive = true,
            IsEmailConfirmed = true,
            Roles = new List<UserRole>()
        };
        user.SetNormalizedNames();

        await _userManager.InitializeOptionsAsync(DefaultTenantId);
        (await _userManager.CreateAsync(user, input.Password)).CheckErrors(LocalizationManager);
        await CurrentUnitOfWork.SaveChangesAsync();

        if (!isClinicianApplicant)
        {
            (await _userManager.AddToRoleAsync(user, MedStaticRoleNames.Tenants.Patient)).CheckErrors(LocalizationManager);
        }

        var profile = await _profileRepository.InsertAsync(new UserRegistrationProfile
        {
            UserId = user.Id,
            AccountType = normalizedAccountType,
            RequestedRegistrationRole = normalizedAccountType,
            IsClinicianApprovalPending = isClinicianApplicant,
            ApprovalStatus = isClinicianApplicant ? MedUserRegistrationConstants.ApprovalStatusPending : MedUserRegistrationConstants.ApprovalStatusApproved,
            ProfessionType = isClinicianApplicant ? NormalizeProfessionType(input.ProfessionType) : null,
            RegulatoryBody = isClinicianApplicant ? NormalizeRegulatoryBody(input.RegulatoryBody) : null,
            RegistrationNumber = isClinicianApplicant ? trimmedRegistrationNumber : null,
            IdNumber = trimmedIdNumber,
            DateOfBirth = input.DateOfBirth,
            RequestedFacilityId = facility?.Id,
            RequestedFacilityName = facility?.Name,
            ClinicianSubmittedAt = isClinicianApplicant ? DateTime.UtcNow : null,
            ClinicianApprovedAt = isClinicianApplicant ? null : DateTime.UtcNow
        });

        await CurrentUnitOfWork.SaveChangesAsync();

        return new RegisterOutput
        {
            UserId = user.Id,
            CanLogin = true,
            RegistrationRole = normalizedAccountType,
            IsClinicianApprovalPending = profile.IsClinicianApprovalPending,
            AuthState = profile.IsClinicianApprovalPending ? "clinician_pending_approval" : "patient"
        };
    }

    [AbpAllowAnonymous]
    public async Task<List<RegistrationFacilityDto>> GetActiveFacilities()
    {
        return (await _facilityRepository.GetAllListAsync(x => x.IsActive))
            .OrderBy(x => x.Name)
            .Select(x => new RegistrationFacilityDto { Id = x.Id, Name = x.Name })
            .ToList();
    }

    public async Task<RegistrationProfileDto> GetMyProfile()
    {
        var userId = GetCurrentUserId();
        var profile = await _profileRepository.FirstOrDefaultAsync(x => x.UserId == userId);
        if (profile == null)
            throw new UserFriendlyException("Registration profile was not found.");

        var user = await _userManager.GetUserByIdAsync(userId);
        var roles = await _userManager.GetRolesAsync(user);
        return Map(user, profile, roles.ToArray());
    }

    internal static RegistrationProfileDto Map(User user, UserRegistrationProfile profile, string[] roles)
    {
        return new RegistrationProfileDto
        {
            Id = profile.Id,
            UserId = profile.UserId,
            UserName = user.UserName,
            FullName = $"{user.Name} {user.Surname}".Trim(),
            EmailAddress = user.EmailAddress,
            PhoneNumber = user.PhoneNumber,
            AccountType = profile.AccountType,
            RequestedRegistrationRole = profile.RequestedRegistrationRole,
            IsClinicianApprovalPending = profile.IsClinicianApprovalPending,
            ApprovalStatus = profile.ApprovalStatus,
            ApprovalDecisionReason = profile.ApprovalDecisionReason,
            ProfessionType = profile.ProfessionType,
            RegulatoryBody = profile.RegulatoryBody,
            RegistrationNumber = profile.RegistrationNumber,
            IdNumber = profile.IdNumber,
            DateOfBirth = profile.DateOfBirth,
            RequestedFacilityId = profile.RequestedFacilityId,
            RequestedFacilityName = profile.RequestedFacilityName,
            ClinicianFacilityId = profile.ClinicianFacilityId,
            ClinicianSubmittedAt = profile.ClinicianSubmittedAt,
            ClinicianApprovedAt = profile.ClinicianApprovedAt,
            ClinicianDeclinedAt = profile.ClinicianDeclinedAt,
            RoleNames = roles ?? Array.Empty<string>()
        };
    }

    private async Task EnsureRoleExistsAsync(string roleName)
    {
        var normalizedRoleName = roleName.ToUpperInvariant();
        var existingRole = await _roleRepository.FirstOrDefaultAsync(role =>
            role.TenantId == DefaultTenantId && role.NormalizedName == normalizedRoleName);
        if (existingRole != null)
            return;

        var role = new Role(DefaultTenantId, roleName, roleName)
        {
            IsStatic = true,
            IsDefault = false
        };
        role.NormalizedName = normalizedRoleName;
        (await _roleManager.CreateAsync(role)).CheckErrors(LocalizationManager);
    }

    private async Task ValidateUniqueRegistrationFieldsAsync(string emailAddress, string idNumber, string registrationNumber, bool isClinicianApplicant)
    {
        var validationErrors = new List<string>();
        var normalizedEmail = emailAddress.Trim().ToUpperInvariant();
        var users = await _userRepository.GetAllListAsync();
        var profiles = await _profileRepository.GetAllListAsync();

        if (users.Any(user => user.TenantId == DefaultTenantId && user.NormalizedEmailAddress == normalizedEmail))
            validationErrors.Add("An account with this email address already exists.");

        if (!string.IsNullOrWhiteSpace(idNumber) && profiles.Any(profile => profile.IdNumber == idNumber))
            validationErrors.Add("An account with this ID number already exists.");

        if (isClinicianApplicant && !string.IsNullOrWhiteSpace(registrationNumber) &&
            profiles.Any(profile =>
                !string.IsNullOrWhiteSpace(profile.RegistrationNumber) &&
                string.Equals(profile.RegistrationNumber, registrationNumber, StringComparison.OrdinalIgnoreCase)))
        {
            validationErrors.Add("A clinician with this registration number already exists.");
        }

        if (validationErrors.Count > 0)
            throw new UserFriendlyException(string.Join(" ", validationErrors));
    }

    private async Task<MedFacility> ResolveRequestedFacilityAsync(RegisterInput input, bool isClinicianApplicant)
    {
        if (!isClinicianApplicant)
            return null;

        if (!input.RequestedFacilityId.HasValue || input.RequestedFacilityId.Value <= 0)
            throw new UserFriendlyException("Requested facility must be selected from the active facility list.");

        var facility = await _facilityRepository.FirstOrDefaultAsync(item => item.Id == input.RequestedFacilityId.Value && item.IsActive);
        if (facility == null)
            throw new UserFriendlyException("Requested facility must be selected from the active facility list.");

        return facility;
    }

    private static void ValidateRegistrationInput(RegisterInput input)
    {
        if (string.IsNullOrWhiteSpace(input.FirstName))
            throw new UserFriendlyException("First name is required.");
        if (string.IsNullOrWhiteSpace(input.LastName))
            throw new UserFriendlyException("Last name is required.");
        if (string.IsNullOrWhiteSpace(input.EmailAddress))
            throw new UserFriendlyException("Email address is required.");
        if (string.IsNullOrWhiteSpace(input.Password))
            throw new UserFriendlyException("Password is required.");
        if (!string.Equals(input.Password, input.ConfirmPassword, StringComparison.Ordinal))
            throw new UserFriendlyException("Password confirmation does not match.");

        var accountType = NormalizeAccountType(input.AccountType);
        if (accountType == MedUserRegistrationConstants.AccountTypeClinician)
        {
            if (string.IsNullOrWhiteSpace(input.RegistrationNumber))
                throw new UserFriendlyException("Registration number is required for clinicians.");
            if (!input.RequestedFacilityId.HasValue || input.RequestedFacilityId.Value <= 0)
                throw new UserFriendlyException("Requested facility must be selected from the active facility list.");
        }
    }

    private static string NormalizeAccountType(string accountType)
    {
        return string.Equals(accountType?.Trim(), MedUserRegistrationConstants.AccountTypeClinician, StringComparison.OrdinalIgnoreCase)
            ? MedUserRegistrationConstants.AccountTypeClinician
            : MedUserRegistrationConstants.AccountTypePatient;
    }

    private static string NormalizeProfessionType(string professionType)
    {
        if (string.IsNullOrWhiteSpace(professionType))
            return null;
        if (professionType.Equals(MedUserRegistrationConstants.ProfessionTypeDoctor, StringComparison.OrdinalIgnoreCase))
            return MedUserRegistrationConstants.ProfessionTypeDoctor;
        if (professionType.Equals(MedUserRegistrationConstants.ProfessionTypeNurse, StringComparison.OrdinalIgnoreCase))
            return MedUserRegistrationConstants.ProfessionTypeNurse;
        if (professionType.Equals(MedUserRegistrationConstants.ProfessionTypeAlliedHealth, StringComparison.OrdinalIgnoreCase))
            return MedUserRegistrationConstants.ProfessionTypeAlliedHealth;
        return MedUserRegistrationConstants.ProfessionTypeOther;
    }

    private static string NormalizeRegulatoryBody(string regulatoryBody)
    {
        if (string.IsNullOrWhiteSpace(regulatoryBody))
            return null;
        if (regulatoryBody.Equals(MedUserRegistrationConstants.RegulatoryBodyHpcsa, StringComparison.OrdinalIgnoreCase))
            return MedUserRegistrationConstants.RegulatoryBodyHpcsa;
        if (regulatoryBody.Equals(MedUserRegistrationConstants.RegulatoryBodySanc, StringComparison.OrdinalIgnoreCase))
            return MedUserRegistrationConstants.RegulatoryBodySanc;
        return MedUserRegistrationConstants.RegulatoryBodyOther;
    }

    private long GetCurrentUserId()
    {
        if (!AbpSession.UserId.HasValue)
            throw new UserFriendlyException("You must be signed in to continue.");
        return AbpSession.UserId.Value;
    }
}
