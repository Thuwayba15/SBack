using Abp.Application.Services.Dto;
using Abp.Domain.Repositories;
using Abp.IdentityFramework;
using Abp.Timing;
using Abp.UI;
using BoxFusion.SheshaPractice.Common.Services.AccountService.DTO;
using BoxFusion.SheshaPractice.Common.Services.Shared;
using BoxFusion.SheshaPractice.Domain.Domain;
using BoxFusion.SheshaPractice.Domain.Enums;
using Shesha;
using Shesha.Authorization.Users;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace BoxFusion.SheshaPractice.Common.Services.AccountService;

public class MedUserRegistrationAppService : SheshaAppServiceBase, IMedUserRegistrationAppService
{
    private readonly IRepository<UserRegistrationProfile, long> _profileRepository;
    private readonly IRepository<MedFacility, int> _facilityRepository;
    private readonly IRepository<ClinicianFacilityAssignment, long> _assignmentRepository;
    private readonly IRepository<User, long> _userRepository;
    private readonly UserManager _userManager;
    private readonly MedAuthHelper _medAuthHelper;

    public MedUserRegistrationAppService(
        IRepository<UserRegistrationProfile, long> profileRepository,
        IRepository<MedFacility, int> facilityRepository,
        IRepository<ClinicianFacilityAssignment, long> assignmentRepository,
        IRepository<User, long> userRepository,
        UserManager userManager,
        MedAuthHelper medAuthHelper)
    {
        _profileRepository = profileRepository;
        _facilityRepository = facilityRepository;
        _assignmentRepository = assignmentRepository;
        _userRepository = userRepository;
        _userManager = userManager;
        _medAuthHelper = medAuthHelper;
    }

    public async Task<PagedResultDto<RegistrationProfileDto>> GetUsers(GetUserRegistrationsInput input)
    {
        await _medAuthHelper.EnsureAdminAsync(GetCurrentUserId());

        var keyword = input.Keyword?.Trim();
        var profiles = (await _profileRepository.GetAllListAsync())
            .Where(x => string.IsNullOrWhiteSpace(input.AccountType) || string.Equals(x.AccountType, input.AccountType, StringComparison.OrdinalIgnoreCase))
            .Where(x => string.IsNullOrWhiteSpace(input.ApprovalStatus) || string.Equals(x.ApprovalStatus, input.ApprovalStatus, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(x => x.CreationTime)
            .ToList();

        var users = await _userRepository.GetAllListAsync();
        var filtered = profiles
            .Select(profile => new { Profile = profile, User = users.FirstOrDefault(x => x.Id == profile.UserId) })
            .Where(x => x.User != null)
            .Where(x =>
                string.IsNullOrWhiteSpace(keyword) ||
                ($"{x.User.Name} {x.User.Surname}".Contains(keyword, StringComparison.OrdinalIgnoreCase)) ||
                (x.User.EmailAddress?.Contains(keyword, StringComparison.OrdinalIgnoreCase) ?? false) ||
                (x.Profile.IdNumber?.Contains(keyword, StringComparison.OrdinalIgnoreCase) ?? false) ||
                (x.Profile.RegistrationNumber?.Contains(keyword, StringComparison.OrdinalIgnoreCase) ?? false))
            .ToList();

        var paged = filtered.Skip(input.SkipCount).Take(input.MaxResultCount <= 0 ? 50 : input.MaxResultCount).ToList();
        var items = await Task.WhenAll(paged.Select(async x =>
        {
            var roles = await _userManager.GetRolesAsync(x.User);
            return AccountAppService.Map(x.User, x.Profile, roles.ToArray());
        }));

        return new PagedResultDto<RegistrationProfileDto>(filtered.Count, items.ToList());
    }

    public async Task<RegistrationProfileDto> GetUserRegistration(EntityDto<long> input)
    {
        await _medAuthHelper.EnsureAdminAsync(GetCurrentUserId());
        return await GetMappedProfileAsync(input.Id);
    }

    public async Task<ListResultDto<RegistrationProfileDto>> GetPendingClinicianApprovals()
    {
        await _medAuthHelper.EnsureAdminAsync(GetCurrentUserId());

        var profiles = (await _profileRepository.GetAllListAsync(x =>
                x.IsClinicianApprovalPending &&
                x.ApprovalStatus == MedUserRegistrationConstants.ApprovalStatusPending))
            .OrderByDescending(x => x.ClinicianSubmittedAt)
            .ToList();

        var items = await Task.WhenAll(profiles.Select(profile => GetMappedProfileAsync(profile.Id)));
        return new ListResultDto<RegistrationProfileDto>(items.ToList());
    }

    public async Task<RegistrationProfileDto> ApproveClinician(ApproveClinicianInput input)
    {
        var approverId = GetCurrentUserId();
        await _medAuthHelper.EnsureAdminAsync(approverId);

        var profile = await _profileRepository.GetAsync(input.Id);
        if (!string.Equals(profile.AccountType, MedUserRegistrationConstants.AccountTypeClinician, StringComparison.OrdinalIgnoreCase))
            throw new UserFriendlyException("Only clinician registrations can be approved.");

        var facilityId = input.FacilityId ?? profile.RequestedFacilityId;
        if (!facilityId.HasValue || facilityId.Value <= 0)
            throw new UserFriendlyException("Clinician approval requires an assigned facility.");

        var facility = await _facilityRepository.FirstOrDefaultAsync(facilityId.Value);
        if (facility == null || !facility.IsActive)
            throw new UserFriendlyException("Clinician approval requires an active facility.");

        var user = await _userManager.GetUserByIdAsync(profile.UserId);
        var roleNames = await _userManager.GetRolesAsync(user);
        if (!roleNames.Contains(MedStaticRoleNames.Tenants.Clinician, StringComparer.OrdinalIgnoreCase))
        {
            (await _userManager.AddToRoleAsync(user, MedStaticRoleNames.Tenants.Clinician)).CheckErrors(LocalizationManager);
        }

        if (roleNames.Contains(MedStaticRoleNames.Tenants.Patient, StringComparer.OrdinalIgnoreCase))
        {
            (await _userManager.RemoveFromRoleAsync(user, MedStaticRoleNames.Tenants.Patient)).CheckErrors(LocalizationManager);
        }

        var existingAssignments = (await _assignmentRepository.GetAllListAsync(x => x.ClinicianUserId == profile.UserId && x.IsActive)).ToList();
        foreach (var assignment in existingAssignments)
        {
            assignment.IsActive = false;
            await _assignmentRepository.UpdateAsync(assignment);
        }

        await _assignmentRepository.InsertAsync(new ClinicianFacilityAssignment
        {
            ClinicianUserId = profile.UserId,
            FacilityId = facility.Id,
            IsActive = true,
            AssignedAt = Clock.Now,
            Notes = string.IsNullOrWhiteSpace(input.DecisionReason) ? "Approved during clinician registration review." : input.DecisionReason.Trim()
        });

        profile.IsClinicianApprovalPending = false;
        profile.ApprovalStatus = MedUserRegistrationConstants.ApprovalStatusApproved;
        profile.ApprovalDecisionReason = input.DecisionReason?.Trim();
        profile.ClinicianFacilityId = facility.Id;
        profile.ClinicianApprovedAt = Clock.Now;
        profile.ClinicianApprovedByUserId = approverId;
        profile.ClinicianDeclinedAt = null;
        profile.ClinicianDeclinedByUserId = null;

        await _profileRepository.UpdateAsync(profile);
        await CurrentUnitOfWork.SaveChangesAsync();

        return await GetMappedProfileAsync(profile.Id);
    }

    public async Task<RegistrationProfileDto> RejectClinician(RejectClinicianInput input)
    {
        var approverId = GetCurrentUserId();
        await _medAuthHelper.EnsureAdminAsync(approverId);

        var profile = await _profileRepository.GetAsync(input.Id);
        if (!string.Equals(profile.AccountType, MedUserRegistrationConstants.AccountTypeClinician, StringComparison.OrdinalIgnoreCase))
            throw new UserFriendlyException("Only clinician registrations can be rejected.");

        profile.IsClinicianApprovalPending = false;
        profile.ApprovalStatus = MedUserRegistrationConstants.ApprovalStatusRejected;
        profile.ApprovalDecisionReason = input.DecisionReason?.Trim();
        profile.ClinicianDeclinedAt = Clock.Now;
        profile.ClinicianDeclinedByUserId = approverId;
        await _profileRepository.UpdateAsync(profile);
        await CurrentUnitOfWork.SaveChangesAsync();

        return await GetMappedProfileAsync(profile.Id);
    }

    private async Task<RegistrationProfileDto> GetMappedProfileAsync(long profileId)
    {
        var profile = await _profileRepository.GetAsync(profileId);
        var user = await _userManager.GetUserByIdAsync(profile.UserId);
        var roles = await _userManager.GetRolesAsync(user);
        return AccountAppService.Map(user, profile, roles.ToArray());
    }

    private long GetCurrentUserId()
    {
        if (!AbpSession.UserId.HasValue)
            throw new UserFriendlyException("You must be signed in to continue.");
        return AbpSession.UserId.Value;
    }
}
