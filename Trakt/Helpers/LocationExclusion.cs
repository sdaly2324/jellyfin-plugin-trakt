using System;
using System.Linq;

namespace Trakt.Helpers;

/// <summary>
/// The per-user "excluded locations" rule: an item whose path sits under one of them never reaches Trakt.
/// </summary>
internal static class LocationExclusion
{
    /// <summary>
    /// Is the path under one of the user's excluded locations.
    /// </summary>
    /// <param name="locationsExcluded">The user's excluded locations; null for a user saved before the setting
    /// existed (no LocationsExcluded element in Trakt.xml), which means none.</param>
    /// <param name="path">The item's path; null means it is under no location.</param>
    /// <returns><c>true</c> if the path is excluded.</returns>
    public static bool IsExcluded(string[] locationsExcluded, string path) =>
        locationsExcluded is not null
        && path is not null
        && locationsExcluded.Any(directory => path.Contains(directory, StringComparison.OrdinalIgnoreCase));
}
