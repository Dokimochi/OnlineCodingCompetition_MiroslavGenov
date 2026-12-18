namespace OnlineCodingCompetition.Judge.Checkers;

using OnlineCodingCompetition.Data.Enums;

/// <summary>
/// Шаблон Strategy: начин за сравняване на изхода на решението с очаквания изход.
/// Всяка задача избира своя начин чрез Problem.CheckerType.
/// </summary>
public interface IOutputChecker
{
    CheckerType Type { get; }

    bool IsCorrect(string expectedOutput, string actualOutput);
}
