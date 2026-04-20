using Abp.Dependency;
using BoxFusion.SheshaPractice.Common.Services.Shared;
using Microsoft.Extensions.Configuration;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace BoxFusion.SheshaPractice.Common.Services.ConsultationService;

/// <summary>
/// Orchestrates consultation draft generation by combining AI output with deterministic fallbacks.
/// </summary>
public partial class ConsultationDraftGenerator : IConsultationDraftGenerator, ITransientDependency
{
    private readonly MedAiOptions _options;

    public ConsultationDraftGenerator(IConfiguration configuration)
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

    public async Task<ConsultationDraftResult> GenerateSubjectiveDraftAsync(ConsultationDraftContext context)
    {
        var fallback = BuildFallbackSubjective(context);
        var aiResult = await TryGenerateJsonAsync(
            "Create a clinician-reviewable SOAP subjective draft. Merge intake handoff with transcript updates into one coherent clinical narrative. Preserve useful timing, symptom progression, associated symptoms, and relevant negatives when supported. Do not diagnose. Never echo raw field keys, booleans, or machine labels. Return JSON with keys source, summary, subjective.",
            new
            {
                context.PathwayName,
                context.ChiefComplaint,
                IntakeSubjective = CleanNarrative(context.IntakeSubjective),
                CurrentSubjective = CleanNarrative(context.CurrentSubjective),
                context.UrgencyLevel,
                context.TranscriptSegments
            });

        if (!aiResult.HasValue)
            return fallback;

        var content = aiResult.Value;
        return new ConsultationDraftResult
        {
            Source = ReadString(content, "source", "openai"),
            Summary = ReadString(content, "summary", fallback.Summary),
            Subjective = ReadString(content, "subjective", fallback.Subjective ?? string.Empty)
        };
    }

    public async Task<ConsultationDraftResult> GenerateAssessmentPlanDraftAsync(ConsultationDraftContext context)
    {
        var fallback = BuildFallbackAssessmentPlan(context);
        var aiResult = await TryGenerateJsonAsync(
            "Create a clinician-reviewable assessment and plan draft from the provided consultation context. Synthesize history, objective findings, vitals, pathway hints, and APC references. Use guarded language when certainty is limited. Do not invent diagnoses or treatment claims. Never echo raw form keys, booleans, or machine labels. Return JSON with keys source, summary, assessment, plan.",
            new
            {
                context.PathwayId,
                context.PathwayName,
                context.ChiefComplaint,
                CurrentSubjective = CleanNarrative(context.CurrentSubjective),
                CurrentObjective = CleanNarrative(context.CurrentObjective),
                context.UrgencyLevel,
                context.TriageExplanation,
                context.LatestVitalsSummary,
                context.ObjectiveFocusHints,
                context.PathwayAssessmentHints,
                context.PathwayPlanHints,
                context.ApcReferenceLinks,
                context.TranscriptSegments
            });

        if (!aiResult.HasValue)
            return fallback;

        var content = aiResult.Value;
        return new ConsultationDraftResult
        {
            Source = ReadString(content, "source", "openai"),
            Summary = ReadString(content, "summary", fallback.Summary),
            Assessment = ReadString(content, "assessment", fallback.Assessment ?? string.Empty),
            Plan = ReadString(content, "plan", fallback.Plan ?? string.Empty)
        };
    }

    private async Task<JsonElement?> TryGenerateJsonAsync(string systemPrompt, object payload)
    {
        if (!_options.Enabled || string.IsNullOrWhiteSpace(_options.ApiKey))
            return null;

        var endpoint = (_options.BaseUrl ?? "https://api.openai.com/v1").TrimEnd('/') + "/chat/completions";

        using var httpClient = new HttpClient();
        httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _options.ApiKey);

        var requestBody = new
        {
            model = _options.Model,
            temperature = 0.2,
            response_format = new { type = "json_object" },
            messages = new object[]
            {
                new { role = "system", content = systemPrompt },
                new { role = "user", content = JsonConvert.SerializeObject(payload) }
            }
        };

        try
        {
            using var content = new StringContent(JsonConvert.SerializeObject(requestBody), Encoding.UTF8, "application/json");
            using var response = await httpClient.PostAsync(endpoint, content);
            if (!response.IsSuccessStatusCode)
                return null;

            var responseJson = await response.Content.ReadAsStringAsync();
            using var responseDocument = JsonDocument.Parse(responseJson);
            var completionContent = responseDocument.RootElement
                .GetProperty("choices")[0]
                .GetProperty("message")
                .GetProperty("content")
                .GetString();
            if (string.IsNullOrWhiteSpace(completionContent))
                return null;

            using var contentDocument = JsonDocument.Parse(completionContent);
            return contentDocument.RootElement.Clone();
        }
        catch
        {
            return null;
        }
    }

    private static string ReadString(JsonElement element, string propertyName, string fallbackValue)
    {
        if (element.TryGetProperty(propertyName, out var property) && property.ValueKind == JsonValueKind.String)
        {
            var value = property.GetString()?.Trim();
            if (!string.IsNullOrWhiteSpace(value))
                return value;
        }

        return fallbackValue;
    }

    private static string FirstNonEmpty(params string[] values)
    {
        return values?.FirstOrDefault(value => !string.IsNullOrWhiteSpace(value)) ?? string.Empty;
    }
}
