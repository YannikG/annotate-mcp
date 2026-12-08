using Annotate.Web;

namespace Annotate.Web.Tests;

public sealed class FuzzyScoreTests
{
    [Theory]
    [InlineData("rvw", "Review plan")]
    [InlineData("RVW", "review plan")]
    [InlineData("r v w", "Review plan")]
    [InlineData("übersicht", "Übersicht")]
    [InlineData("ÜBERSICHT", "übersicht")]
    public void ACharacterSequenceInOrderMatchesWhateverTheCase(string query, string text)
    {
        Assert.NotNull(FuzzyScore.Of(query, text));
    }

    [Theory]
    [InlineData("wvr", "Review plan")]
    [InlineData("xyz", "Review plan")]
    [InlineData("reviewx", "Review")]
    [InlineData("", "Review plan")]
    [InlineData("   ", "Review plan")]
    public void ACharacterOutOfOrderOrMissingDoesNotMatch(string query, string text)
    {
        Assert.Null(FuzzyScore.Of(query, text));
    }

    [Fact]
    public void ANullTextDoesNotMatch()
    {
        Assert.Null(FuzzyScore.Of("a", null));
    }

    [Fact]
    public void AContiguousRunScoresHigherThanScatteredCharacters()
    {
        int contiguous = FuzzyScore.Of("rev", "A review")!.Value;
        int scattered = FuzzyScore.Of("rev", "A rxexv")!.Value;

        Assert.True(contiguous > scattered);
    }

    [Fact]
    public void AMatchAtWordStartsScoresHigherThanOneInsideWords()
    {
        int wordStarts = FuzzyScore.Of("pr", "big plan review")!.Value;
        int inside = FuzzyScore.Of("pr", "sprint")!.Value;

        Assert.True(wordStarts > inside);
    }

    [Fact]
    public void AMatchAtTheStartOfTheTextScoresHigherThanOneLater()
    {
        int start = FuzzyScore.Of("plan", "Plan notes")!.Value;
        int later = FuzzyScore.Of("plan", "Notes plan")!.Value;

        Assert.True(start > later);
    }
}