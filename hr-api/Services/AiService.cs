using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace hr_api.Services;

public class AiService : IAiService
{
    private readonly HttpClient _httpClient;
    private readonly string _apiKey;
    private readonly string _apiUrl;
    private readonly string _model;

    public AiService(HttpClient httpClient, IConfiguration config)
    {
        _httpClient = httpClient;
        _apiKey = config["AiSettings:ApiKey"] ?? throw new Exception("AiSettings:ApiKey не задан");
        _apiUrl = config["AiSettings:ApiUrl"] ?? "https://api.groq.com/openai/v1/chat/completions";
        _model = config["AiSettings:Model"] ?? "qwen/qwen3-32b";
    }

    public async Task<string> AnalyzeVacancyAsync(string rawDescription, string? language)
    {
        string lang = language == "en" ? "English" : "Russian";
        string systemPrompt = $$"""
            Ты HR-аналитик. Извлеки из текста вакансии ключевые тезисы и фильтры отбора.
            Верни ответ СТРОГО в формате валидного JSON без markdown-обертки со следующей структурой:
            {"must_have_skills": [], "nice_to_have_skills": [], "min_experience_years": 0, "hard_filters": [], "key_tasks": []}
            Язык значений: {{lang}}. Не выдумывай требования, которых нет в тексте.
            """;

        return await SendChatRequestAsync(systemPrompt, rawDescription, jsonMode: true);
    }

    public async Task<(int Score, string Summary)> EvaluateCandidateAsync(string criteria, string rawResume, string language)
    {
        string lang = language == "en" ? "English" : "Russian";
        string systemPrompt = $$"""
            Ты технический рекрутер. Оцени релевантность резюме строго по критериям вакансии.
            ЗАПРЕЩЕНО оценивать личные качества (soft skills) и выдумывать факты, которых нет в резюме.
            Верни ответ СТРОГО в формате JSON:
            {"score": 0, "summary": "краткая объективная сводка по совпадению навыков и опыта"}
            Поле score — целое число от 0 до 100. Язык summary: {{lang}}.
            """;

        string userMessage = $"КРИТЕРИИ ВАКАНСИИ:\n{criteria}\n\nРЕЗЮМЕ КАНДИДАТА:\n{rawResume}";
        string responseJson = await SendChatRequestAsync(systemPrompt, userMessage, jsonMode: true);

        using var doc = JsonDocument.Parse(responseJson);
        int score = doc.RootElement.GetProperty("score").GetInt32();
        string summary = doc.RootElement.GetProperty("summary").GetString() ?? "";

        return (score, summary);
    }

    public async Task<string> GenerateRecommendationLetterAsync(
        string vacancyText,
        string resumeText,
        string? recruiterNotes,
        string? template,
        string language)
    {
        string lang = language == "en" ? "English" : "Russian";
        string systemPrompt = $"""
            Составь профессиональное сопроводительное/рекомендательное письмо по кандидату для нанимающего менеджера (ЛПР).
            Используй ТОЛЬКО факты из вакансии, резюме и комментариев рекрутера. Ничего не выдумывай.
            Язык письма: {lang}.
            """;

        string userMessage = $"""
            ВАКАНСИЯ: {vacancyText}
            РЕЗЮМЕ: {resumeText}
            КОММЕНТАРИЙ РЕКРУТЕРА: {recruiterNotes ?? "Нет"}
            ШАБЛОН СТРУКТУРЫ: {template ?? "Стандартное деловое представление кандидата"}
            """;

        return await SendChatRequestAsync(systemPrompt, userMessage, jsonMode: false);
    }

    private async Task<string> SendChatRequestAsync(string systemPrompt, string userPrompt, bool jsonMode)
    {
        var requestBody = new
        {
            model = _model,
            temperature = 0.1,
            response_format = jsonMode ? new { type = "json_object" } : null,
            messages = new[]
            {
                new { role = "system", content = systemPrompt },
                new { role = "user", content = userPrompt }
            }
        };

        var request = new HttpRequestMessage(HttpMethod.Post, _apiUrl);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _apiKey);
        request.Content = new StringContent(JsonSerializer.Serialize(requestBody), Encoding.UTF8, "application/json");

        var response = await _httpClient.SendAsync(request);
        response.EnsureSuccessStatusCode();

        string responseString = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(responseString);
        
        string content = doc.RootElement
            .GetProperty("choices")[0]
            .GetProperty("message")
            .GetProperty("content")
            .GetString() ?? string.Empty;

        // Вырезаем тег размышлений <think>...</think>, если Qwen его вернет
        content = Regex.Replace(content, @"<think>[\s\S]*?</think>\s*", string.Empty);

        return content.Trim();
    }
}