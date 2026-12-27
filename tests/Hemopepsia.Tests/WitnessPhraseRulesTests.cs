using Hemopepsia.Core;
using Xunit;

namespace Hemopepsia.Tests;

public sealed class WitnessPhraseRulesTests
{
    [Fact]
    public void ParsesOnePhrasePerNonEmptyLineAndTrims()
    {
        IReadOnlyList<string> phrases = WitnessPhraseRules.Parse(
        [
            "  Ugh. Disgusting.  ",
            "",
            "   ",
            "Damn cannibals.",
            "I'd rather starve.",
            "What in the wastes is wrong with you?",
            "Keep that corpse muncher away from me.",
        ]);

        Assert.Equal(
        [
            "Ugh. Disgusting.",
            "Damn cannibals.",
            "I'd rather starve.",
            "What in the wastes is wrong with you?",
            "Keep that corpse muncher away from me.",
        ], phrases);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(12)]
    public void ParsedCountFollowsTheFileLineCount(int count)
    {
        string[] lines = Enumerable.Range(0, count).Select(i => $"line {i}").ToArray();

        Assert.Equal(count, WitnessPhraseRules.Parse(lines).Count);
    }

    [Fact]
    public void EmptyOrWhitespaceOnlyLinesMeanNoRemarks()
    {
        Assert.Empty(WitnessPhraseRules.Parse(["", "  ", "\t"]));
    }
}
