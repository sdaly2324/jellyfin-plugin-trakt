using Xunit;

namespace Trakt.Tests;

/// <summary>
/// Which progress values trakt.tv accepts on <c>/scrobble/pause</c>.
/// Measured against the live API (2026-08-02): 5 is accepted; 0 and -1 are rejected with 422
/// "Progress should be at least 1.0% to pause."; 99.9, 100, 100.5 and 105.37 are rejected with 422
/// "Progress is N%. Use stop to scrobble.". A TV client that pauses while it buffers, or stops a few
/// seconds in, sends a pause at well under 1%, and every one of those came back as a logged 422.
/// </summary>
public sealed class PauseScrobbleTests
{
    [Theory]
    [InlineData(1.0f)]
    [InlineData(5.0f)]
    [InlineData(50.0f)]
    [InlineData(99.0f)]
    public void CanScrobblePause_AcceptedProgress_IsTrue(float progressPercent)
    {
        Assert.True(ServerMediator.CanScrobblePause(progressPercent));
    }

    [Theory]
    [InlineData(-1.0f)]
    [InlineData(0.0f)]
    [InlineData(0.1f)] // a stop 3 s into a 50-minute special
    [InlineData(0.99f)]
    [InlineData(99.9f)]
    [InlineData(100.0f)]
    [InlineData(105.37f)]
    public void CanScrobblePause_RejectedProgress_IsFalse(float progressPercent)
    {
        Assert.False(ServerMediator.CanScrobblePause(progressPercent));
    }
}
