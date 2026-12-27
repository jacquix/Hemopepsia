using Hemopepsia.Core;
using Xunit;

namespace Hemopepsia.Tests;

public sealed class HemopepsiaNoteIdentityTests
{
    [Fact]
    public void NoteIdentityIsStableAndNamespaced()
    {
        Assert.Equal("hemopepsia.tech_hunters_notes", HemopepsiaNoteIdentity.Id);
        Assert.StartsWith(ModIdentity.Id + ".", HemopepsiaNoteIdentity.Id);
    }

    [Fact]
    public void NoteTitleUsesTheRequestedWording()
    {
        Assert.Equal("Tech Hunter's Notes: Hemopepsia", HemopepsiaNoteIdentity.Title);
    }
}
