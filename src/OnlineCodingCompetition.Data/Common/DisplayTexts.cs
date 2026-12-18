namespace OnlineCodingCompetition.Data.Common;

using OnlineCodingCompetition.Data.Enums;

/// <summary>Текстове на български за стойностите на изброимите типове.</summary>
public static class DisplayTexts
{
    public static string ToText(this SubmissionStatus status) => status switch
    {
        SubmissionStatus.Queued => "В опашката",
        SubmissionStatus.Running => "Проверява се",
        SubmissionStatus.Accepted => "Прието",
        SubmissionStatus.WrongAnswer => "Грешен отговор",
        SubmissionStatus.TimeLimitExceeded => "Превишено време",
        SubmissionStatus.MemoryLimitExceeded => "Превишена памет",
        SubmissionStatus.RuntimeError => "Грешка при изпълнение",
        SubmissionStatus.CompilationError => "Грешка при компилиране",
        SubmissionStatus.SystemError => "Системна грешка",
        _ => status.ToString(),
    };

    public static string ToText(this TestVerdict verdict) => verdict switch
    {
        TestVerdict.Accepted => "Прието",
        TestVerdict.WrongAnswer => "Грешен отговор",
        TestVerdict.TimeLimitExceeded => "Превишено време",
        TestVerdict.MemoryLimitExceeded => "Превишена памет",
        TestVerdict.RuntimeError => "Грешка при изпълнение",
        _ => verdict.ToString(),
    };

    public static string ToText(this ScoringType type) => type switch
    {
        ScoringType.Ioi => "IOI – сбор от точките",
        ScoringType.Icpc => "ICPC – решени задачи и наказателно време",
        _ => type.ToString(),
    };

    public static string ToText(this CheckerType type) => type switch
    {
        CheckerType.Exact => "Точно съвпадение",
        CheckerType.Tokens => "Дума по дума",
        _ => type.ToString(),
    };

    /// <summary>Дали проверката на решението е приключила.</summary>
    public static bool IsFinal(this SubmissionStatus status) =>
        status is not (SubmissionStatus.Queued or SubmissionStatus.Running);
}
