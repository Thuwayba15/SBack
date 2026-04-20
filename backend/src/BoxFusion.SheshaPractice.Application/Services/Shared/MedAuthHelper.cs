using Abp.Dependency;
using Abp.Domain.Repositories;
using Abp.UI;
using BoxFusion.SheshaPractice.Domain.Domain;
using BoxFusion.SheshaPractice.Domain.Enums;
using Microsoft.Extensions.Configuration;
using Shesha.Authorization.Users;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace BoxFusion.SheshaPractice.Common.Services.Shared;

public class MedAuthHelper : ITransientDependency
{
    private readonly UserManager _userManager;
    private readonly IRepository<UserRegistrationProfile, long> _profileRepository;
    private readonly IConfiguration _configuration;

    public MedAuthHelper(
        UserManager userManager,
        IRepository<UserRegistrationProfile, long> profileRepository,
        IConfiguration configuration)
    {
        _userManager = userManager;
        _profileRepository = profileRepository;
        _configuration = configuration;
    }

    public async Task EnsureApprovedClinicianAsync(long userId)
    {
        var user = await _userManager.GetUserByIdAsync(userId);
        var roles = await _userManager.GetRolesAsync(user);
        if (roles.Contains(MedStaticRoleNames.Tenants.Admin, StringComparer.OrdinalIgnoreCase) ||
            roles.Contains(MedStaticRoleNames.Host.Admin, StringComparer.OrdinalIgnoreCase))
        {
            return;
        }

        var profile = await _profileRepository.FirstOrDefaultAsync(x => x.UserId == userId);
        if (IsClinicianApprovalBypassEnabled())
        {
            return;
        }

        if (profile == null ||
            !string.Equals(profile.AccountType, MedUserRegistrationConstants.AccountTypeClinician, StringComparison.OrdinalIgnoreCase) ||
            !string.Equals(profile.ApprovalStatus, MedUserRegistrationConstants.ApprovalStatusApproved, StringComparison.OrdinalIgnoreCase) ||
            profile.IsClinicianApprovalPending)
        {
            throw new UserFriendlyException("An approved clinician account is required for this action.");
        }
    }

    public bool IsClinicianApprovalBypassEnabled()
    {
        return bool.TryParse(_configuration?["MedStream:Security:AllowUnprofiledClinicianAccess"], out var enabled) && enabled;
    }

    public async Task EnsureAdminAsync(long userId)
    {
        var user = await _userManager.GetUserByIdAsync(userId);
        var roles = await _userManager.GetRolesAsync(user);
        if (!roles.Contains(MedStaticRoleNames.Tenants.Admin, StringComparer.OrdinalIgnoreCase) &&
            !roles.Contains(MedStaticRoleNames.Host.Admin, StringComparer.OrdinalIgnoreCase))
        {
            throw new UserFriendlyException("An administrator account is required for this action.");
        }
    }
}
