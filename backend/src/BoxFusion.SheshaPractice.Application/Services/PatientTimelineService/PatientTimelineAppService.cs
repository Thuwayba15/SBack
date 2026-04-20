using Abp.Authorization;
using Abp.Domain.Repositories;
using Abp.Timing;
using Abp.UI;
using BoxFusion.SheshaPractice.Common.Services.PatientTimelineService.DTO;
using BoxFusion.SheshaPractice.Common.Services.Shared;
using BoxFusion.SheshaPractice.Domain.Domain;
using BoxFusion.SheshaPractice.Domain.Enums;
using Shesha;
using System.Linq;
using System.Threading.Tasks;

namespace BoxFusion.SheshaPractice.Common.Services.PatientTimelineService;

public class PatientTimelineAppService : SheshaAppServiceBase, IPatientTimelineAppService
{
    private readonly IRepository<Visit, long> _visitRepository;
    private readonly IRepository<MedFacility, int> _facilityRepository;
    private readonly IRepository<SymptomIntake, long> _symptomRepository;
    private readonly IRepository<TriageAssessment, long> _triageRepository;
    private readonly IRepository<QueueTicket, long> _queueRepository;
    private readonly IRepository<QueueEvent, long> _queueEventRepository;
    private readonly IRepository<EncounterNote, long> _noteRepository;
    private readonly IRepository<PatientAccessGrant, long> _grantRepository;
    private readonly IRepository<PatientAccessAudit, long> _auditRepository;
    private readonly MedAuthHelper _medAuthHelper;

    public PatientTimelineAppService(
        IRepository<Visit, long> visitRepository,
        IRepository<MedFacility, int> facilityRepository,
        IRepository<SymptomIntake, long> symptomRepository,
        IRepository<TriageAssessment, long> triageRepository,
        IRepository<QueueTicket, long> queueRepository,
        IRepository<QueueEvent, long> queueEventRepository,
        IRepository<EncounterNote, long> noteRepository,
        IRepository<PatientAccessGrant, long> grantRepository,
        IRepository<PatientAccessAudit, long> auditRepository,
        MedAuthHelper medAuthHelper)
    {
        _visitRepository = visitRepository;
        _facilityRepository = facilityRepository;
        _symptomRepository = symptomRepository;
        _triageRepository = triageRepository;
        _queueRepository = queueRepository;
        _queueEventRepository = queueEventRepository;
        _noteRepository = noteRepository;
        _grantRepository = grantRepository;
        _auditRepository = auditRepository;
        _medAuthHelper = medAuthHelper;
    }

    public async Task<PatientTimelineDto> GetPatientTimeline(GetPatientTimelineInput input)
    {
        if (input.PatientUserId <= 0)
            throw new UserFriendlyException("Patient user id is required.");

        var clinicianId = GetCurrentUserId();
        await _medAuthHelper.EnsureApprovedClinicianAsync(clinicianId);
        var visits = (await _visitRepository.GetAllListAsync(x => x.PatientUserId == input.PatientUserId)).OrderByDescending(x => x.VisitDate).ToList();
        var accessVisit = visits.FirstOrDefault(x => x.AssignedClinicianUserId == clinicianId);
        var activeGrant = (await _grantRepository.GetAllListAsync(x => x.PatientUserId == input.PatientUserId && x.ClinicianUserId == clinicianId && x.IsActive)).OrderByDescending(x => x.GrantedAt).FirstOrDefault();
        if (accessVisit == null && activeGrant == null)
            throw new AbpAuthorizationException("You are not authorized to view this patient timeline.");

        var accessReason = accessVisit != null ? MedPatientAccessConstants.AccessReasonAssignedVisit : MedPatientAccessConstants.AccessReasonActiveGrant;
        await _auditRepository.InsertAsync(new PatientAccessAudit
        {
            PatientUserId = input.PatientUserId,
            ClinicianUserId = clinicianId,
            VisitId = accessVisit?.Id ?? activeGrant?.VisitId,
            FacilityId = accessVisit?.FacilityId ?? activeGrant?.FacilityId,
            AccessType = MedPatientAccessConstants.AccessTypeTimelineRead,
            AccessReason = accessReason,
            Notes = "Patient timeline viewed.",
            AccessedAt = Clock.Now
        });
        await CurrentUnitOfWork.SaveChangesAsync();

        return await BuildTimelineAsync(input.PatientUserId, true);
    }

    public Task<PatientTimelineDto> GetMyTimeline()
    {
        return BuildTimelineAsync(GetCurrentUserId(), false);
    }

    private async Task<PatientTimelineDto> BuildTimelineAsync(long patientUserId, bool isClinicianView)
    {
        var visits = (await _visitRepository.GetAllListAsync(x => x.PatientUserId == patientUserId)).OrderByDescending(x => x.VisitDate).ToList();
        var facilities = await _facilityRepository.GetAllListAsync();
        var notes = await _noteRepository.GetAllListAsync();
        var triage = await _triageRepository.GetAllListAsync();
        var queue = await _queueRepository.GetAllListAsync();
        var queueEvents = await _queueEventRepository.GetAllListAsync();
        var symptoms = await _symptomRepository.GetAllListAsync();

        return new PatientTimelineDto
        {
            IsClinicianView = isClinicianView,
            Patient = new PatientTimelinePatientDto
            {
                PatientUserId = patientUserId,
                PatientName = $"Patient {patientUserId}",
                IdNumber = isClinicianView ? $"PAT-{patientUserId}" : null
            },
            Visits = visits.Select(visit =>
            {
                var note = notes.Where(x => x.VisitId == visit.Id).OrderByDescending(x => x.Id).FirstOrDefault();
                var triageAssessment = triage.Where(x => x.VisitId == visit.Id).OrderByDescending(x => x.Id).FirstOrDefault();
                var queueTicket = queue.Where(x => x.VisitId == visit.Id).OrderByDescending(x => x.LastStatusChangedAt).FirstOrDefault();
                var intake = symptoms.Where(x => x.VisitId == visit.Id).OrderByDescending(x => x.Id).FirstOrDefault();
                var facility = facilities.FirstOrDefault(x => x.Id == visit.FacilityId);
                var summary = isClinicianView ? note?.ClinicianTimelineSummary : note?.PatientTimelineSummary;
                if (string.IsNullOrWhiteSpace(summary))
                    summary = intake?.SubjectiveSummary ?? note?.Assessment ?? "Visit summary unavailable.";

                return new PatientTimelineVisitDto
                {
                    VisitId = visit.Id,
                    VisitDate = visit.VisitDate,
                    FacilityName = facility?.Name ?? "Unknown facility",
                    Summary = summary,
                    SummarySource = string.IsNullOrWhiteSpace(isClinicianView ? note?.ClinicianTimelineSummary : note?.PatientTimelineSummary) ? "derived_fallback" : "encounter_note",
                    UrgencyLevel = isClinicianView ? triageAssessment?.UrgencyLevel : null,
                    QueueStatus = queueTicket?.QueueStatus
                };
            }).ToList(),
            Timeline = queueEvents.OrderByDescending(x => x.EventAt).Select(x => new PatientTimelineEventDto
            {
                EventType = "consultation",
                EventAt = x.EventAt,
                Title = x.EventType,
                Description = x.Notes
            }).ToList()
        };
    }

    private long GetCurrentUserId()
    {
        if (!AbpSession.UserId.HasValue)
            throw new UserFriendlyException("You must be signed in to continue.");
        return AbpSession.UserId.Value;
    }
}
