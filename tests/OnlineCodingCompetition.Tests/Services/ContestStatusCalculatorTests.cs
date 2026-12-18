namespace OnlineCodingCompetition.Tests.Services;

using OnlineCodingCompetition.Services.Contests;

public class ContestStatusCalculatorTests
{
    private static readonly DateTime RegistrationStart = new(2027, 3, 1, 0, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime RegistrationEnd = new(2027, 3, 9, 0, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Start = new(2027, 3, 10, 9, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime End = new(2027, 3, 10, 13, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData("2027-02-20T00:00:00Z", ContestStatus.Upcoming)]
    [InlineData("2027-03-01T00:00:00Z", ContestStatus.RegistrationOpen)]
    [InlineData("2027-03-05T00:00:00Z", ContestStatus.RegistrationOpen)]
    [InlineData("2027-03-09T12:00:00Z", ContestStatus.RegistrationClosed)]
    [InlineData("2027-03-10T09:00:00Z", ContestStatus.Running)]
    [InlineData("2027-03-10T12:59:59Z", ContestStatus.Running)]
    [InlineData("2027-03-10T13:00:00Z", ContestStatus.Finished)]
    public void Calculate_ReturnsStatusForTime(string now, ContestStatus expected)
    {
        var utcNow = DateTime.Parse(now, null, System.Globalization.DateTimeStyles.AdjustToUniversal);

        var status = ContestStatusCalculator.Calculate(true, RegistrationStart, RegistrationEnd, Start, End, utcNow);

        Assert.Equal(expected, status);
    }

    [Fact]
    public void Calculate_UnpublishedContest_IsDraftEvenWhileRunning()
    {
        var status = ContestStatusCalculator.Calculate(false, RegistrationStart, RegistrationEnd, Start, End, Start.AddMinutes(5));

        Assert.Equal(ContestStatus.Draft, status);
    }
}
