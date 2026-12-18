using System;
using MediaBrowser.Controller.Entities;
using Trakt.Helpers;
using Xunit;

namespace Trakt.Tests;

/// <summary>
/// The Trakt sync must never leave a watched item in Jellyfin's Continue Watching row. That row lists every
/// item with a saved playback position, whether or not it is played, so the sync has to (a) clear the position
/// when it marks an item watched, and (b) never import a Trakt paused position onto a watched item.
/// Found on a Trakt account shared by two Jellyfin users: each one's pauses landed on the other's watched episodes.
/// </summary>
public class PlayStateImportTests
{
    private static readonly DateTime Earlier = new(2026, 9, 26, 23, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Later = Earlier.AddHours(1);

    private static UserItemData NewUserData(bool played = false, long positionTicks = 0, DateTime? lastPlayed = null) =>
        new() { Key = "item", Played = played, PlaybackPositionTicks = positionTicks, LastPlayedDate = lastPlayed };

    [Fact]
    public void MarkWatched_SetsPlayedAndClearsThePosition()
    {
        var userData = NewUserData(positionTicks: 8_400_000_000);

        PlayStateImport.MarkWatched(userData);

        Assert.True(userData.Played);
        Assert.Equal(0, userData.PlaybackPositionTicks);
    }

    [Fact]
    public void MarkWatched_LeavesPlayCountAndLastPlayedAlone()
    {
        var userData = NewUserData(positionTicks: 1, lastPlayed: Earlier);
        userData.PlayCount = 3;

        PlayStateImport.MarkWatched(userData);

        Assert.Equal(3, userData.PlayCount);
        Assert.Equal(Earlier, userData.LastPlayedDate);
    }

    [Fact]
    public void MarkWatched_WithNoPosition_StaysAtZero()
    {
        var userData = NewUserData();

        PlayStateImport.MarkWatched(userData);

        Assert.True(userData.Played);
        Assert.Equal(0, userData.PlaybackPositionTicks);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("earlier")]
    [InlineData("later")]
    public void ShouldImportPausedProgress_IsFalseForAWatchedItem_WhateverTheDates(string pausedWhen)
    {
        DateTime? pausedAt = pausedWhen switch { "earlier" => Earlier, "later" => Later, _ => null };

        Assert.False(PlayStateImport.ShouldImportPausedProgress(NewUserData(played: true, lastPlayed: Earlier), pausedAt));
        Assert.False(PlayStateImport.ShouldImportPausedProgress(NewUserData(played: true), pausedAt));
    }

    [Fact]
    public void ShouldImportPausedProgress_IsTrueForAnUnwatchedItemNeverPlayedLocally()
    {
        Assert.True(PlayStateImport.ShouldImportPausedProgress(NewUserData(), Earlier));
        Assert.True(PlayStateImport.ShouldImportPausedProgress(NewUserData(), null));
    }

    [Fact]
    public void ShouldImportPausedProgress_IsTrueWhenThePauseIsNewerThanTheLastLocalPlay()
    {
        Assert.True(PlayStateImport.ShouldImportPausedProgress(NewUserData(lastPlayed: Earlier), Later));
    }

    [Fact]
    public void ShouldImportPausedProgress_IsFalseWhenThePauseIsOlderOrSameAsTheLastLocalPlay()
    {
        Assert.False(PlayStateImport.ShouldImportPausedProgress(NewUserData(lastPlayed: Later), Earlier));
        Assert.False(PlayStateImport.ShouldImportPausedProgress(NewUserData(lastPlayed: Earlier), Earlier));
    }

    [Fact]
    public void ShouldImportPausedProgress_IsFalseWhenThePauseHasNoDateButTheItemWasPlayedLocally()
    {
        Assert.False(PlayStateImport.ShouldImportPausedProgress(NewUserData(lastPlayed: Earlier), null));
    }
}
