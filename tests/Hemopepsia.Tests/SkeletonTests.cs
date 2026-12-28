using System.Text.Json;
using Hemopepsia.Core;
using Xunit;

namespace Hemopepsia.Tests;

public sealed class SkeletonTests
{
    [Fact]
    public void IdentityIsStable()
    {
        Assert.Equal("hemopepsia", ModIdentity.Id);
        Assert.Equal("Hemopepsia", ModIdentity.Name);
        Assert.False(string.IsNullOrWhiteSpace(ModIdentity.Version));
    }

    [Fact]
    public void PackagedManifestMatchesTheIdentityAndMeitouPin()
    {
        var root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../.."));
        var manifestPath = Path.Combine(root, "mod", "Hemopepsia", "meitou.json");
        using var document = JsonDocument.Parse(File.ReadAllText(manifestPath));
        var rootElement = document.RootElement;

        Assert.Equal(ModIdentity.Id, rootElement.GetProperty("id").GetString());
        Assert.Equal(ModIdentity.Version, rootElement.GetProperty("version").GetString());
        Assert.Equal(11, rootElement.GetProperty("apiVersion").GetInt32());
        Assert.Equal(">=0.56.0 <0.57.0", rootElement.GetProperty("gameVersion").GetString());
        Assert.Equal("Hemopepsia.Meitou.HemopepsiaMod", rootElement.GetProperty("entry").GetString());
    }
}
