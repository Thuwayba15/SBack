using Abp.Application.Services.Dto;
using Abp.Domain.Repositories;
using Abp.Timing;
using Abp.UI;
using BoxFusion.SheshaPractice.Common.Services.FacilityService.DTO;
using BoxFusion.SheshaPractice.Common.Services.Shared;
using BoxFusion.SheshaPractice.Domain.Domain;
using BoxFusion.SheshaPractice.Domain.Enums;
using Shesha;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace BoxFusion.SheshaPractice.Common.Services.FacilityService;

public class FacilityAppService : SheshaAppServiceBase, IFacilityAppService
{
    private readonly IRepository<MedFacility, int> _facilityRepository;
    private readonly IRepository<ClinicianFacilityAssignment, long> _assignmentRepository;
    private readonly MedAuthHelper _medAuthHelper;

    public FacilityAppService(
        IRepository<MedFacility, int> facilityRepository,
        IRepository<ClinicianFacilityAssignment, long> assignmentRepository,
        MedAuthHelper medAuthHelper)
    {
        _facilityRepository = facilityRepository;
        _assignmentRepository = assignmentRepository;
        _medAuthHelper = medAuthHelper;
    }

    public async Task<PagedResultDto<FacilityDto>> GetAll(PagedFacilityResultRequestDto input)
    {
        var keyword = input.Keyword?.Trim();
        var items = (await _facilityRepository.GetAllListAsync())
            .Where(x => string.IsNullOrWhiteSpace(keyword) ||
                        (x.Name?.Contains(keyword, StringComparison.OrdinalIgnoreCase) ?? false) ||
                        (x.Code?.Contains(keyword, StringComparison.OrdinalIgnoreCase) ?? false) ||
                        (x.Province?.Contains(keyword, StringComparison.OrdinalIgnoreCase) ?? false) ||
                        (x.District?.Contains(keyword, StringComparison.OrdinalIgnoreCase) ?? false))
            .Where(x => !input.IsActive.HasValue || x.IsActive == input.IsActive.Value)
            .OrderBy(x => x.Name)
            .ToList();

        var paged = items.Skip(input.SkipCount).Take(input.MaxResultCount <= 0 ? 50 : input.MaxResultCount).ToList();
        return new PagedResultDto<FacilityDto>(items.Count, paged.Select(Map).ToList());
    }

    public async Task<FacilityDto> Get(EntityDto<int> input)
    {
        return Map(await _facilityRepository.GetAsync(input.Id));
    }

    public async Task<FacilityDto> Create(CreateUpdateFacilityDto input)
    {
        await _medAuthHelper.EnsureAdminAsync(GetCurrentUserId());
        Validate(input);
        var entity = new MedFacility
        {
            Name = input.Name?.Trim(),
            Code = input.Code?.Trim(),
            FacilityType = input.FacilityType?.Trim(),
            Province = input.Province?.Trim(),
            District = input.District?.Trim(),
            Address = input.Address?.Trim(),
            IsActive = input.IsActive
        };

        entity = await _facilityRepository.InsertAsync(entity);
        await CurrentUnitOfWork.SaveChangesAsync();
        return Map(entity);
    }

    public async Task<FacilityDto> Update(UpdateFacilityDto input)
    {
        await _medAuthHelper.EnsureAdminAsync(GetCurrentUserId());
        Validate(input);
        var entity = await _facilityRepository.GetAsync(input.Id);
        entity.Name = input.Name?.Trim();
        entity.Code = input.Code?.Trim();
        entity.FacilityType = input.FacilityType?.Trim();
        entity.Province = input.Province?.Trim();
        entity.District = input.District?.Trim();
        entity.Address = input.Address?.Trim();
        entity.IsActive = input.IsActive;
        await _facilityRepository.UpdateAsync(entity);
        await CurrentUnitOfWork.SaveChangesAsync();
        return Map(entity);
    }

    public async Task Delete(EntityDto<int> input)
    {
        await _medAuthHelper.EnsureAdminAsync(GetCurrentUserId());
        await _facilityRepository.DeleteAsync(input.Id);
    }

    public async Task<FacilityDto> SetActivation(SetFacilityActivationInput input)
    {
        await _medAuthHelper.EnsureAdminAsync(GetCurrentUserId());
        var entity = await _facilityRepository.GetAsync(input.Id);
        entity.IsActive = input.IsActive;
        await _facilityRepository.UpdateAsync(entity);
        return Map(entity);
    }

    public async Task AssignClinician(AssignClinicianFacilityInput input)
    {
        await _medAuthHelper.EnsureAdminAsync(GetCurrentUserId());
        var facility = await _facilityRepository.GetAsync(input.FacilityId);
        if (!facility.IsActive)
        {
            throw new UserFriendlyException("Clinicians can only be assigned to active facilities.");
        }

        var existing = (await _assignmentRepository.GetAllListAsync(x => x.ClinicianUserId == input.ClinicianUserId && x.IsActive)).ToList();
        foreach (var assignment in existing)
        {
            assignment.IsActive = false;
            await _assignmentRepository.UpdateAsync(assignment);
        }

        await _assignmentRepository.InsertAsync(new ClinicianFacilityAssignment
        {
            ClinicianUserId = input.ClinicianUserId,
            FacilityId = input.FacilityId,
            IsActive = true,
            AssignedAt = Clock.Now,
            Notes = $"Assigned to facility {facility.Name}"
        });
        await CurrentUnitOfWork.SaveChangesAsync();
    }

    public async Task<ListResultDto<FacilityDto>> GetActiveList()
    {
        var items = (await _facilityRepository.GetAllListAsync(x => x.IsActive)).OrderBy(x => x.Name).Select(Map).ToList();
        return new ListResultDto<FacilityDto>(items);
    }

    private static void Validate(CreateUpdateFacilityDto input)
    {
        if (!string.IsNullOrWhiteSpace(input.FacilityType) && !MedFacilityConstants.SupportedFacilityTypes.Contains(input.FacilityType))
        {
            throw new UserFriendlyException("Facility type must be selected from the supported list.");
        }

        if (!string.IsNullOrWhiteSpace(input.Province) && !MedFacilityConstants.SupportedProvinces.Contains(input.Province))
        {
            throw new UserFriendlyException("Province must be selected from the supported South African province list.");
        }
    }

    private static FacilityDto Map(MedFacility facility)
    {
        return new FacilityDto
        {
            Id = facility.Id,
            Name = facility.Name,
            Code = facility.Code,
            FacilityType = facility.FacilityType,
            Province = facility.Province,
            District = facility.District,
            Address = facility.Address,
            IsActive = facility.IsActive
        };
    }

    private long GetCurrentUserId()
    {
        if (!AbpSession.UserId.HasValue)
            throw new UserFriendlyException("You must be signed in to continue.");
        return AbpSession.UserId.Value;
    }
}
