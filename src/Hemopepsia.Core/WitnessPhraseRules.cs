namespace Hemopepsia.Core;

/// <summary>Parsing rules for the user-editable witness phrase file.</summary>
public static class WitnessPhraseRules
{
    public static IReadOnlyList<string> Parse(IEnumerable<string> lines)
    {
        ArgumentNullException.ThrowIfNull(lines);
        var phrases = new List<string>();
        foreach (string line in lines)
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            phrases.Add(line.Trim());
        }

        return phrases;
    }
}
