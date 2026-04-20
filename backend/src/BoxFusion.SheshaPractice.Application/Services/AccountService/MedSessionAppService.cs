using Abp.Auditing;
using Abp.Domain.Repositories;
using Abp.UI;
using BoxFusion.SheshaPractice.Common.Services.AccountService.DTO;
using BoxFusion.SheshaPractice.Domain.Domain;
using BoxFusion.SheshaPractice.Domain.Enums;
using Shesha;
using Shesha.Authorization.Users;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;

namespace BoxFusion.SheshaPractice.Common.Services.AccountService;

public class MedSessionAppService : SheshaAppServiceBase, IMedSessionAppService
{
    private readonly UserManager _userManager;
    private readonly IRepository<UserRegistrationProfile, long> _profileRepository;

    public MedSessionAppService(
        UserManager userManager,
        IRepository<UserRegistrationProfile, long> profileRepository)
    {
        _userManager = userManager;
        _profileRepository = profileRepository;
    }

    [DisableAuditing]
    public async Task<CurrentLoginInformationsOutput> GetCurrentLoginInformations()
    {
        if (!AbpSession.UserId.HasValue)
            throw new UserFriendlyException("You must be signed in to continue.");

        var currentUser = await _userManager.GetUserByIdAsync(AbpSession.UserId.Value);
        var profile = await _profileRepository.FirstOrDefaultAsync(x => x.UserId == currentUser.Id);
        var roles = (await _userManager.GetRolesAsync(currentUser)).ToArray();

        return new CurrentLoginInformationsOutput
        {
            Application = new ApplicationInfoDto
            {
                Version = Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? "1.0.0",
                Features =
                {
                    ["facilityManagement"] = true,
                    ["patientIntake"] = true,
                    ["queueOperations"] = true,
                    ["consultation"] = true,
                    ["patientTimeline"] = true,
                    ["clinicianApproval"] = true
                }
            },
            User = new CurrentLoginUserDto
            {
                Id = currentUser.Id,
                UserName = currentUser.UserName,
                Name = currentUser.Name,
                Surname = currentUser.Surname,
                EmailAddress = currentUser.EmailAddress,
                PhoneNumber = currentUser.PhoneNumber,
                RoleNames = roles,
                AccountType = profile?.AccountType,
                ApprovalStatus = profile?.ApprovalStatus,
                IsClinicianApprovalPending = profile?.IsClinicianApprovalPending ?? false,
                ClinicianFacilityId = profile?.ClinicianFacilityId,
                AuthState = ResolveAuthState(profile, roles)
            }
        };
    }

    private static string ResolveAuthState(UserRegistrationProfile profile, string[] roles)
    {
        if (roles.Contains(MedStaticRoleNames.Tenants.Admin))
            return "admin";
        if (profile == null)
            return "authenticated";
        if (profile.IsClinicianApprovalPending)
            return "clinician_pending_approval";
        if (string.Equals(profile.AccountType, MedUserRegistrationConstants.AccountTypeClinician))
            return "clinician";
        return "patient";
    }
}
