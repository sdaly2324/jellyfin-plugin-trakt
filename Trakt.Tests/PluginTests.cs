using System.IO;
using MediaBrowser.Common.Configuration;
using MediaBrowser.Model.Serialization;
using Moq;
using Xunit;

namespace Trakt.Tests;

/// <summary>
/// The fork's build stamp (Directory.Build.props InformationalVersion, "30.0.0.0-sean.1") must reach the Dashboard.
/// The plugin card shows only the numeric version, and Jellyfin rewrites meta.json's description from
/// <see cref="Plugin.Description"/> at every start, so the description is where the stamp has to come from.
/// </summary>
public class PluginTests
{
    [Fact]
    public void Description_EndsWithTheForkBuildStamp()
    {
        var paths = new Mock<IApplicationPaths>();
        paths.SetupGet(p => p.PluginsPath).Returns(Path.GetTempPath());
        paths.SetupGet(p => p.PluginConfigurationsPath).Returns(Path.GetTempPath());

        var plugin = new Plugin(paths.Object, Mock.Of<IXmlSerializer>());

        // The SDK appends "+<commit>" to the assembly's InformationalVersion; the Dashboard gets the stamp alone.
        Assert.Matches(
            @"^Sync your library to trakt\.tv and scrobble your watch status\. Fork build \d+(\.\d+){3}-sean\.[1-9]\d*\.$",
            plugin.Description);
    }
}
