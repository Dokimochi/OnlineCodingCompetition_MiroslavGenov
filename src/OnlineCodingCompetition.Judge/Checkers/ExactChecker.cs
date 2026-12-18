namespace OnlineCodingCompetition.Judge.Checkers;

using OnlineCodingCompetition.Data.Enums;

/// <summary>
/// Редовете трябва да съвпадат точно. Пренебрегват се само интервалите в края на всеки ред,
/// празните редове в края и разликата между \r\n и \n.
/// </summary>
public class ExactChecker : IOutputChecker
{
    public CheckerType Type => CheckerType.Exact;

    public bool IsCorrect(string expectedOutput, string actualOutput) =>
        Normalize(expectedOutput).SequenceEqual(Normalize(actualOutput));

    private static IEnumerable<string> Normalize(string text)
    {
        var lines = text.Replace("\r\n", "\n").Split('\n').Select(l => l.TrimEnd()).ToList();
        while (lines.Count > 0 && lines[^1].Length == 0)
        {
            lines.RemoveAt(lines.Count - 1);
        }

        return lines;
    }
}
