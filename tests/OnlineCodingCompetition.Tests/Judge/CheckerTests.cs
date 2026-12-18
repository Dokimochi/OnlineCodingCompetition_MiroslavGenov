namespace OnlineCodingCompetition.Tests.Judge;

using OnlineCodingCompetition.Data.Enums;
using OnlineCodingCompetition.Judge.Checkers;

public class CheckerTests
{
    [Theory]
    [InlineData("3\n", "3")]
    [InlineData("1 2\n3 4", "1 2  \r\n3 4\n\n")]
    public void Exact_IgnoresTrailingWhitespaceAndEmptyLines(string expected, string actual) =>
        Assert.True(new ExactChecker().IsCorrect(expected, actual));

    [Theory]
    [InlineData("1 2", "1  2")]
    [InlineData("1\n2", "1 2")]
    [InlineData("3", "4")]
    public void Exact_RequiresSameLines(string expected, string actual) =>
        Assert.False(new ExactChecker().IsCorrect(expected, actual));

    [Theory]
    [InlineData("1 2 3", "1\n2\n3\n")]
    [InlineData("hello world", "  hello   world  ")]
    public void Tokens_IgnoresWhitespace(string expected, string actual) =>
        Assert.True(new TokensChecker().IsCorrect(expected, actual));

    [Theory]
    [InlineData("1 2 3", "1 2")]
    [InlineData("10", "010")]
    [InlineData("Yes", "yes")]
    public void Tokens_ComparesEachToken(string expected, string actual) =>
        Assert.False(new TokensChecker().IsCorrect(expected, actual));

    [Fact]
    public void Factory_ReturnsCheckerForType()
    {
        var factory = new CheckerFactory(new IOutputChecker[] { new ExactChecker(), new TokensChecker() });

        Assert.IsType<ExactChecker>(factory.Get(CheckerType.Exact));
        Assert.IsType<TokensChecker>(factory.Get(CheckerType.Tokens));
    }
}
