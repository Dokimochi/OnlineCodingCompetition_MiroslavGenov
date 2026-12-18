namespace OnlineCodingCompetition.Services.Common;

/// <summary>Буквите на задачите в състезанието: A, B, C …</summary>
public static class ProblemLabels
{
    public static string ForPosition(int position) =>
        position < 26 ? ((char)('A' + position)).ToString() : $"Z{position - 25}";
}
