namespace hr_api.Services;

public interface IAiService
{
    // Выделяет ключевые тезисы и фильтры из описания вакансии
    Task<string> AnalyzeVacancyAsync(string rawDescription, string? language);

    // Оценивает релевантность резюме по критериям вакансии (возвращает балл 0-100 и сводку)
    Task<(int Score, string Summary)> EvaluateCandidateAsync(string criteria, string rawResume, string language);

    // Генерирует рекомендательное/сопроводительное письмо для ЛПР
    Task<string> GenerateRecommendationLetterAsync(
        string vacancyText,
        string resumeText,
        string? recruiterNotes,
        string? template,
        string language);
}