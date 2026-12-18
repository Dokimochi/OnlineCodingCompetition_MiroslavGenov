namespace OnlineCodingCompetition.Judge.Checkers;

using OnlineCodingCompetition.Data.Enums;

/// <summary>Сравнява думите (числата) една по една, без значение колко интервала и нови редове има между тях.</summary>
public class TokensChecker : IOutputChecker
{
    private static readonly char[] Separators = { ' ', '\t', '\r', '\n' };

    public CheckerType Type => CheckerType.Tokens;

    public bool IsCorrect(string expectedOutput, string actualOutput) =>
        Split(expectedOutput).SequenceEqual(Split(actualOutput), StringComparer.Ordinal);

    private static string[] Split(string text) => text.Split(Separators, StringSplitOptions.RemoveEmptyEntries);
}
