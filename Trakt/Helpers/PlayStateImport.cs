using System;
using MediaBrowser.Controller.Entities;

namespace Trakt.Helpers;

/// <summary>
/// Rules for writing Trakt's watched and paused state onto a Jellyfin user's item data.
/// Jellyfin's Continue Watching row lists every item with a saved playback position, played or not, so
/// neither rule may leave a position on an item this sync knows is watched.
/// </summary>
internal static class PlayStateImport
{
    /// <summary>
    /// Marks an item watched and clears its saved position, as Jellyfin's own mark-played does. Without the
    /// clear, an item paused on this server and later finished elsewhere stays in Continue Watching.
    /// </summary>
    /// <param name="userData">The user's data for the item.</param>
    public static void MarkWatched(UserItemData userData)
    {
        userData.Played = true;
        userData.PlaybackPositionTicks = 0;
    }

    /// <summary>
    /// Whether a Trakt paused position should be written onto the item. Never onto a watched item: Trakt keeps
    /// a pause entry until it is removed, so a few seconds of a rewatch (often by another Jellyfin user sharing
    /// the Trakt account) would otherwise put a watched item back in Continue Watching on every sync.
    /// A rewatch paused on this server still keeps its position: that is Jellyfin's playback code, not this sync.
    /// </summary>
    /// <param name="userData">The user's data for the item, after this sync's watched/unwatched import.</param>
    /// <param name="pausedAt">When Trakt recorded the pause, if it parsed.</param>
    /// <returns><c>true</c> to import the paused position.</returns>
    public static bool ShouldImportPausedProgress(UserItemData userData, DateTime? pausedAt)
    {
        if (userData.Played)
        {
            return false;
        }

        var lastPlayed = userData.LastPlayedDate;
        return lastPlayed == null || (pausedAt != null && lastPlayed < pausedAt);
    }
}
