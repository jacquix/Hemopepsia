using Hemopepsia.Core;
using Xunit;

namespace Hemopepsia.Tests;

public sealed class BloodBagPhraseFileTests
{
    [Fact]
    public void PackagedBloodBagPhrasesContainTheFiveRequestedDefaults()
    {
        var root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../.."));
        string path = Path.Combine(root, "mod", "Hemopepsia", "blood_bag_phrases.txt");

        IReadOnlyList<string> phrases = WitnessPhraseRules.Parse(File.ReadAllLines(path));

        Assert.Equal(
        [
            "Get away from me, bloodsucker!",
            "No! Stay away!",
            "Filthy creature. I hate you.",
            "Please let me go!",
            "I'll kill you when I get out of here.",
        ], phrases);
    }
}
