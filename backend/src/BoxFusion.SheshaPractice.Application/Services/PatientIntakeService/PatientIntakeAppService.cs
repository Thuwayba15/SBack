using Abp.Domain.Repositories;
using Abp.Timing;
using Abp.UI;
using BoxFusion.SheshaPractice.Common.Services.PatientIntakeService.DTO;
using BoxFusion.SheshaPractice.Common.Services.PatientIntakeService.Pathways;
using BoxFusion.SheshaPractice.Common.Services.Shared;
using BoxFusion.SheshaPractice.Domain.Domain;
using BoxFusion.SheshaPractice.Domain.Enums;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using Shesha;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace BoxFusion.SheshaPractice.Common.Services.PatientIntakeService;

public partial class PatientIntakeAppService : SheshaAppServiceBase, IPatientIntakeAppService
{
    private readonly IRepository<Visit, long> _visitRepository;
    private readonly IRepository<SymptomIntake, long> _symptomRepository;
    private readonly IRepository<TriageAssessment, long> _triageRepository;
    private readonly IRepository<QueueTicket, long> _queueRepository;
    private readonly IRepository<QueueEvent, long> _queueEventRepository;
    private readonly IRepository<MedFacility, int> _facilityRepository;
    private readonly IPathwayExecutionEngine _pathwayExecutionEngine;
    private readonly IPathwayExtractionService _pathwayExtractionService;
    private readonly IApcFallbackQuestionService _apcFallbackQuestionService;
    private readonly IPathwayDefinitionProvider _definitionProvider;

    public PatientIntakeAppService(
        IRepository<Visit, long> visitRepository,
        IRepository<SymptomIntake, long> symptomRepository,
        IRepository<TriageAssessment, long> triageRepository,
        IRepository<QueueTicket, long> queueRepository,
        IRepository<QueueEvent, long> queueEventRepository,
        IRepository<MedFacility, int> facilityRepository,
        IPathwayExecutionEngine pathwayExecutionEngine,
        IPathwayExtractionService pathwayExtractionService,
        IApcFallbackQuestionService apcFallbackQuestionService,
        IPathwayDefinitionProvider definitionProvider)
    {
        _visitRepository = visitRepository;
        _symptomRepository = symptomRepository;
        _triageRepository = triageRepository;
        _queueRepository = queueRepository;
        _queueEventRepository = queueEventRepository;
        _facilityRepository = facilityRepository;
        _pathwayExecutionEngine = pathwayExecutionEngine;
        _pathwayExtractionService = pathwayExtractionService;
        _apcFallbackQuestionService = apcFallbackQuestionService;
        _definitionProvider = definitionProvider;
    }

    public async Task<PatientCheckInOutput> CheckIn(PatientCheckInInput input)
    {
        if (input == null || input.SelectedFacilityId <= 0)
            throw new UserFriendlyException("Select your hospital before continuing.");

        var facility = await _facilityRepository.FirstOrDefaultAsync(input.SelectedFacilityId);
        if (facility == null || !facility.IsActive)
            throw new UserFriendlyException("The selected hospital is no longer available.");

        var visit = await _visitRepository.InsertAsync(new Visit
        {
            PatientUserId = GetCurrentUserId(),
            FacilityId = facility.Id,
            VisitDate = Clock.Now,
            Status = MedPatientIntakeConstants.VisitStatusIntakeInProgress,
            PathwayKey = MedPatientIntakeConstants.UnassignedPathwayKey
        });
        await CurrentUnitOfWork.SaveChangesAsync();

        return new PatientCheckInOutput
        {
            VisitId = visit.Id,
            FacilityId = facility.Id,
            FacilityName = facility.Name,
            StartedAt = visit.VisitDate,
            PathwayKey = visit.PathwayKey
        };
    }

    public async Task<CaptureSymptomsOutput> CaptureSymptoms(CaptureSymptomsInput input)
    {
        if (string.IsNullOrWhiteSpace(input.FreeText) && (input.SelectedSymptoms?.Count ?? 0) == 0)
            throw new UserFriendlyException("Please provide symptom text or select at least one symptom.");

        var visit = await EnsureCurrentPatientVisitAsync(input.VisitId);
        var intake = await GetOrCreateIntakeAsync(visit.Id);
        intake.FreeTextComplaint = input.FreeText?.Trim() ?? string.Empty;
        intake.SelectedSymptoms = SerializeStringList(input.SelectedSymptoms);
        intake.SubmittedAt = Clock.Now;
        await _symptomRepository.UpdateAsync(intake);
        await CurrentUnitOfWork.SaveChangesAsync();
        return new CaptureSymptomsOutput { CapturedAt = intake.SubmittedAt };
    }

    public async Task<ExtractSymptomsOutput> ExtractSymptoms(ExtractSymptomsInput input)
    {
        var visit = await EnsureCurrentPatientVisitAsync(input.VisitId);
        var intake = await GetOrCreateIntakeAsync(visit.Id);
        var extraction = await _pathwayExtractionService.ExtractAsync(input.FreeText ?? string.Empty, input.SelectedSymptoms ?? new List<string>());

        intake.FreeTextComplaint = string.IsNullOrWhiteSpace(input.FreeText) ? intake.FreeTextComplaint : input.FreeText.Trim();
        intake.SelectedSymptoms = SerializeStringList(input.SelectedSymptoms);
        intake.ExtractedPrimarySymptoms = SerializeStringList(extraction.ExtractedPrimarySymptoms);
        intake.ExtractionSource = extraction.ExtractionSource;
        intake.MappedInputValues = JsonConvert.SerializeObject(extraction.MappedInputValues ?? new Dictionary<string, object>());
        intake.SubmittedAt = Clock.Now;

        visit.PathwayKey = string.IsNullOrWhiteSpace(extraction.SelectedPathwayId)
            ? MedPatientIntakeConstants.DefaultPathwayKey
            : extraction.SelectedPathwayId;

        await _symptomRepository.UpdateAsync(intake);
        await _visitRepository.UpdateAsync(visit);
        await CurrentUnitOfWork.SaveChangesAsync();

        return new ExtractSymptomsOutput
        {
            ExtractedPrimarySymptoms = extraction.ExtractedPrimarySymptoms,
            ExtractionSource = extraction.ExtractionSource,
            LikelyPathwayIds = extraction.LikelyPathwayIds,
            Candidates = extraction.Candidates.Select(MapClassificationCandidate).ToList(),
            SelectedPathwayKey = visit.PathwayKey,
            IntakeMode = extraction.IntakeMode,
            ConfidenceBand = extraction.ConfidenceBand,
            ShouldAskDisambiguation = extraction.ShouldAskDisambiguation,
            DisambiguationPrompt = extraction.DisambiguationPrompt,
            FallbackSectionIds = extraction.FallbackSectionIds,
            FallbackSummaryIds = extraction.FallbackSummaryIds,
            MappedInputValues = extraction.MappedInputValues,
            FollowUpPlans = extraction.FollowUpPlans.Select(x => new FollowUpPlanDto
            {
                PlanKey = x.PlanKey,
                Title = x.Title,
                PathwayKey = x.PathwayKey,
                PrimarySymptom = x.PrimarySymptom,
                IntakeMode = x.IntakeMode,
                FallbackSummaryIds = x.FallbackSummaryIds
            }).ToList()
        };
    }

    [HttpPost]
    public async Task<GetIntakeQuestionsOutput> GetQuestions(GetIntakeQuestionsInput input)
    {
        if (input.UseApcFallback)
        {
            return new GetIntakeQuestionsOutput
            {
                QuestionSet = await _apcFallbackQuestionService.GenerateQuestionsAsync(
                    input.FreeText ?? string.Empty,
                    input.SelectedSymptoms ?? new List<string>(),
                    input.ExtractedPrimarySymptoms ?? new List<string>(),
                    input.FallbackSummaryIds ?? new List<string>())
            };
        }

        var execution = _pathwayExecutionEngine.Execute(new PathwayExecutionRequest
        {
            PathwayId = input.PathwayKey,
            StageId = string.IsNullOrWhiteSpace(input.StageId) ? "patient_intake" : input.StageId.Trim(),
            Audience = string.IsNullOrWhiteSpace(input.Audience) ? "patient" : input.Audience.Trim(),
            PrimarySymptoms = string.IsNullOrWhiteSpace(input.PrimarySymptom) ? Array.Empty<string>() : new[] { input.PrimarySymptom.Trim() },
            Answers = input.Answers ?? new Dictionary<string, object>(),
            Observations = input.Observations ?? new Dictionary<string, object>()
        });

        return new GetIntakeQuestionsOutput
        {
            QuestionSet = execution.NextQuestions.Select(MapPathwayInputToQuestion).ToList(),
            RuleTrace = MapRuleTrace(execution.RuleTrace)
        };
    }

    [HttpPost]
    public Task<GetIntakeQuestionsOutput> LoadQuestions(GetIntakeQuestionsInput input) => GetQuestions(input);
}
