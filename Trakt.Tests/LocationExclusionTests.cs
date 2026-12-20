using Trakt.Helpers;
using Xunit;

namespace Trakt.Tests;

/// <summary>
/// A Trakt user saved before the "excluded locations" setting existed has no LocationsExcluded element in
/// Trakt.xml, so it loads as null. The library-sync queue called .Any() on that null for every movie, episode and
/// series it processed, threw ArgumentNullException (Parameter 'source'), and dropped the rest of that user's batch.
/// Seen on MANCAVE for the second of two Trakt users, on every library add or update (2026-12-17 to 12-19).
/// </summary>
public class LocationExclusionTests
{
    private const string MoviePath = @"C:\jellyfin-media-mounts\Ex18T-2-Latest\Kodi1\Video\Movies\Copacabana\Copacabana.mkv";

    [Fact]
    public void IsExcluded_NullLocationList_IsFalseAndDoesNotThrow()
    {
        Assert.False(LocationExclusion.IsExcluded(null, MoviePath));
    }

    [Fact]
    public void IsExcluded_EmptyLocationList_IsFalse()
    {
        Assert.False(LocationExclusion.IsExcluded([], MoviePath));
    }

    [Fact]
    public void IsExcluded_PathUnderAnExcludedLocation_IsTrue()
    {
        Assert.True(LocationExclusion.IsExcluded([@"C:\elsewhere", @"C:\jellyfin-media-mounts\Ex18T-2-Latest\Kodi1\Video\Movies"], MoviePath));
    }

    [Fact]
    public void IsExcluded_MatchIgnoresCase()
    {
        Assert.True(LocationExclusion.IsExcluded([@"c:\JELLYFIN-MEDIA-MOUNTS\ex18t-2-latest\kodi1\video\movies"], MoviePath));
    }

    [Fact]
    public void IsExcluded_PathOutsideEveryExcludedLocation_IsFalse()
    {
        Assert.False(LocationExclusion.IsExcluded([@"C:\jellyfin-media-mounts\Ex18T-2-Latest\Kodi1\Video\TV"], MoviePath));
    }

    [Fact]
    public void IsExcluded_NullPath_IsFalseAndDoesNotThrow()
    {
        Assert.False(LocationExclusion.IsExcluded([@"C:\jellyfin-media-mounts"], null));
    }

    [Fact]
    public void IsExcluded_NullPathAndNullLocationList_IsFalse()
    {
        Assert.False(LocationExclusion.IsExcluded(null, null));
    }
}
