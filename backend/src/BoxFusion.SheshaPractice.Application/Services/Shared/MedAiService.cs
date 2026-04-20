using Abp.Dependency;
using BoxFusion.SheshaPractice.Common.Services.ConsultationService.DTO;
using BoxFusion.SheshaPractice.Common.Services.PatientIntakeService.DTO;
using BoxFusion.SheshaPractice.Domain.Enums;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace BoxFusion.SheshaPractice.Common.Services.Shared;

public class MedAiService : IMedAiService, ITransientDependency
{
    private readonly MedAiOptions _options;

    public MedAiService(IConfiguration configuration)
    {
        var section = configuration.GetSection("MedStream:Ai");
        _options = new MedAiOptions
        {
            Enabled = bool.TryParse(section["Enabled"], out var enabled) && enabled,
            Provider = FirstNonEmpty(section["Provider"], "OpenAI"),
            ApiKey = section["ApiKey"],
            BaseUrl = FirstNonEmpty(section["BaseUrl"], "https://api.openai.com/v1"),
            Model = FirstNonEmpty(section["Model"], "gpt-4o-mini")
        };
        _options.ApiKey = FirstNonEmpty(
            Environment.GetEnvironmentVariable("MEDSTREAM_AI_API_KEY"),
            Environment.GetEnvironmentVariable("OPENAI_API_KEY"),
            _options.ApiKey);
        _options.BaseUrl = FirstNonEmpty(Environment.GetEnvironmentVariable("MEDSTREAM_AI_BASE_URL"), _options.BaseUrl);
        _options.Model = FirstNonEmpty(Environment.GetEnvironmentVariable("MEDSTREAM_AI_MODEL"), _options.Model);
    }

    public async Task<ExtractSymptomsOutput> TryExtractSymptomsAsync(string freeText, List<string> selectedSymptoms)
    {
        if (!IsConfigured())
            return null;

        var prompt = $@"
You are assisting a South African clinic intake workflow.
Return only JSON with these fields:
extractedPrimarySymptoms: string[]
likelyPathwayIds: string[]
selectedPathwayKey: string
confidenceBand: ""low"" | ""medium"" | ""high""
mappedInputValues: object

Allowed selectedPathwayKey values:
- cough_or_difficulty_breathing
- hand_or_upper_limb_injury
- general_unspecified_complaint

Patient free text: {freeText}
Selected symptoms: {string.Join(", ", selectedSymptoms ?? new List<string>())}";

        var content = await CompleteAsync(prompt);
        if (string.IsNullOrWhiteSpace(content))
            return null;

        var result = TryDeserialize<AiSymptomExtractionResult>(content);
        if (result == null)
            return null;

        var selectedPathway = NormalizePathway(result.SelectedPathwayKey);
        var extractedSymptoms = result.ExtractedPrimarySymptoms?.Where(x => !string.IsNullOrWhiteSpace(x)).Distinct().ToList() ?? new List<string>();
        var likelyPathways = result.LikelyPathwayIds?.Where(x => !string.IsNullOrWhiteSpace(x)).Select(NormalizePathway).Distinct().ToList() ?? new List<string>();
        if (!likelyPathways.Contains(selectedPathway))
            likelyPathways.Insert(0, selectedPathway);

        return new ExtractSymptomsOutput
        {
            ExtractedPrimarySymptoms = extractedSymptoms,
            ExtractionSource = MedPatientIntakeConstants.ExtractionSourceAi,
            LikelyPathwayIds = likelyPathways,
            SelectedPathwayKey = selectedPathway,
            IntakeMode = selectedPathway == MedPatientIntakeConstants.GeneralFallbackPathwayKey
                ? MedPatientIntakeConstants.IntakeModeApcFallback
                : MedPatientIntakeConstants.IntakeModeApprovedJson,
            ConfidenceBand = string.IsNullOrWhiteSpace(result.ConfidenceBand) ? "medium" : result.ConfidenceBand,
            ShouldAskDisambiguation = false,
            FallbackSummaryIds = selectedPathway == MedPatientIntakeConstants.GeneralFallbackPathwayKey ? new List<string> { "general_concern" } : new List<string>(),
            MappedInputValues = result.MappedInputValues ?? new Dictionary<string, object>(),
            FollowUpPlans = BuildFollowUpPlans(selectedPathway, extractedSymptoms)
        };
    }

    public async Task<ConsultationAiDraftDto> TryGenerateSubjectiveDraftAsync(string intakeSubjective, string existingSubjective, string transcriptText)
    {
        if (!IsConfigured())
            return null;

        var prompt = $@"
Draft the SUBJECTIVE section of a SOAP note from the intake and transcript.
Return only JSON with one field: subjective.
Do not invent facts. Keep it concise and clinically useful.

Intake subjective:
{intakeSubjective}

Existing subjective:
{existingSubjective}

Consultation transcript:
{transcriptText}";

        var content = await CompleteAsync(prompt);
        var result = TryDeserialize<ConsultationAiDraftDto>(content);
        return string.IsNullOrWhiteSpace(result?.Subjective) ? null : result;
    }

    public async Task<ConsultationAiDraftDto> TryGenerateAssessmentPlanDraftAsync(string subjective, string objective, string triageSummary, string vitalsSummary)
    {
        if (!IsConfigured())
            return null;

        var prompt = $@"
Draft the ASSESSMENT and PLAN sections of a SOAP note.
Return only JSON with fields: assessment, plan.
Do not invent diagnoses. Include uncertainty where needed. Keep it clinician-reviewable.

Subjective:
{subjective}

Objective:
{objective}

Triage:
{triageSummary}

Vitals:
{vitalsSummary}";

        var content = await CompleteAsync(prompt);
        var result = TryDeserialize<ConsultationAiDraftDto>(content);
        return string.IsNullOrWhiteSpace(result?.Assessment) && string.IsNullOrWhiteSpace(result?.Plan) ? null : result;
    }

    private bool IsConfigured()
    {
        return _options.Enabled && !string.IsNullOrWhiteSpace(_options.ApiKey) && !string.IsNullOrWhiteSpace(_options.Model);
    }

    private async Task<string> CompleteAsync(string userPrompt)
    {
        try
        {
            using var httpClient = new HttpClient { BaseAddress = new Uri(NormalizeBaseUrl(_options.BaseUrl)) };
            httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _options.ApiKey);

            var request = new
            {
                model = _options.Model,
                temperature = 0.2,
                response_format = new { type = "json_object" },
                messages = new object[]
                {
                    new { role = "system", content = "You are a clinical assistant. Return strict JSON only. Your output is a draft for clinician review, not final medical advice." },
                    new { role = "user", content = userPrompt }
                }
            };

            var response = await httpClient.PostAsync("chat/completions", new StringContent(JsonSerializer.Serialize(request), Encoding.UTF8, "application/json"));
            if (!response.IsSuccessStatusCode)
                return null;

            var responseJson = await response.Content.ReadAsStringAsync();
            var completion = TryDeserialize<ChatCompletionResponse>(responseJson);
            return completion?.Choices?.FirstOrDefault()?.Message?.Content;
        }
        catch
        {
            return null;
        }
    }

    private static T TryDeserialize<T>(string json) where T : class
    {
        if (string.IsNullOrWhiteSpace(json))
            return null;

        try
        {
            var trimmed = json.Trim();
            var jsonStart = trimmed.IndexOf('{');
            var jsonEnd = trimmed.LastIndexOf('}');
            if (jsonStart >= 0 && jsonEnd >= jsonStart)
                trimmed = trimmed.Substring(jsonStart, jsonEnd - jsonStart + 1);

            return JsonSerializer.Deserialize<T>(trimmed, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });
        }
        catch
        {
            return null;
        }
    }

    private static string NormalizeBaseUrl(string baseUrl)
    {
        var value = string.IsNullOrWhiteSpace(baseUrl) ? "https://api.openai.com/v1" : baseUrl.Trim();
        return value.EndsWith("/") ? value : $"{value}/";
    }

    private static string NormalizePathway(string pathwayKey)
    {
        return pathwayKey switch
        {
            "cough_or_difficulty_breathing" => "cough_or_difficulty_breathing",
            "hand_or_upper_limb_injury" => "hand_or_upper_limb_injury",
            _ => MedPatientIntakeConstants.GeneralFallbackPathwayKey
        };
    }

    private static List<FollowUpPlanDto> BuildFollowUpPlans(string selectedPathway, List<string> symptoms)
    {
        var primarySymptom = symptoms.FirstOrDefault() ?? "General Complaint";
        if (selectedPathway == MedPatientIntakeConstants.GeneralFallbackPathwayKey)
        {
            return new List<FollowUpPlanDto>
            {
                new()
                {
                    PlanKey = "fallback",
                    Title = "General follow-up",
                    PathwayKey = selectedPathway,
                    PrimarySymptom = primarySymptom,
                    IntakeMode = MedPatientIntakeConstants.IntakeModeApcFallback,
                    FallbackSummaryIds = new List<string> { "general_concern" }
                }
            };
        }

        return new List<FollowUpPlanDto>
        {
            new()
            {
                PlanKey = selectedPathway == "cough_or_difficulty_breathing" ? "respiratory" : "injury",
                Title = selectedPathway == "cough_or_difficulty_breathing" ? "Respiratory follow-up" : "Upper limb injury follow-up",
                PathwayKey = selectedPathway,
                PrimarySymptom = primarySymptom,
                IntakeMode = MedPatientIntakeConstants.IntakeModeApprovedJson
            }
        };
    }

    private static string FirstNonEmpty(params string[] values)
    {
        return values?.FirstOrDefault(value => !string.IsNullOrWhiteSpace(value)) ?? string.Empty;
    }

    private class AiSymptomExtractionResult
    {
        public List<string> ExtractedPrimarySymptoms { get; set; } = new();
        public List<string> LikelyPathwayIds { get; set; } = new();
        public string SelectedPathwayKey { get; set; }
        public string ConfidenceBand { get; set; }
        public Dictionary<string, object> MappedInputValues { get; set; } = new();
    }

    private class ChatCompletionResponse
    {
        public List<ChatCompletionChoice> Choices { get; set; } = new();
    }

    private class ChatCompletionChoice
    {
        public ChatCompletionMessage Message { get; set; }
    }

    private class ChatCompletionMessage
    {
        public string Content { get; set; }
    }
}
